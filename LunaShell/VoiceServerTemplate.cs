namespace LunaShell
{
    internal static class VoiceServerTemplate
    {
        public const string PythonServerScript = """"
# LunaShell 本地语音修复服务 (零依赖启动 + 可选 F5-TTS 日语神经修复)
# 启动: python voice_inpaint_server.py --port 8765
# 若需 AI 脑补被彻底静音的音节:
#   pip install f5-tts soundfile numpy
#   并将日语模型 (如 HuggingFace Jmica/F5TTS) 的 model.pt / vocab.txt 放到 scripts/f5_ja/ 下
import argparse
import base64
import io
import json
import os
import struct
import tempfile
import wave
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

F5_MODEL = None
F5_ERR = "未安装 f5-tts 或未放置日语模型 (scripts/f5_ja/model.pt + vocab.txt)"


def try_load_f5():
    global F5_MODEL, F5_ERR
    try:
        from f5_tts.api import F5TTS

        base_dir = os.path.dirname(os.path.abspath(__file__))
        ckpt = os.environ.get("F5TTS_CKPT") or os.path.join(base_dir, "f5_ja", "model.pt")
        vocab = os.environ.get("F5TTS_VOCAB") or os.path.join(base_dir, "f5_ja", "vocab.txt")
        if os.path.isfile(ckpt) and os.path.isfile(vocab):
            F5_MODEL = F5TTS(model="F5TTS_Base", ckpt_file=ckpt, vocab_file=vocab)
            F5_ERR = ""
            print(f"[OK] 已加载 F5-TTS 日语模型: {ckpt}")
        else:
            F5_ERR = f"缺少日语模型文件: {ckpt} / {vocab}"
            print(f"[INFO] {F5_ERR}，当前以基础边界插值模式运行")
    except Exception as e:
        F5_ERR = str(e)
        print(f"[INFO] 未加载 F5-TTS ({F5_ERR})，当前以基础边界插值模式运行")


def run_inpaint(raw_wav: bytes, text: str, spans: list) -> tuple[bytes, str]:
    if F5_MODEL is not None:
        import soundfile as sf

        with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as fin:
            fin.write(raw_wav)
            in_path = fin.name
        try:
            wav, sr, _ = F5_MODEL.infer(ref_file=in_path, ref_text="", gen_text=text)
            buf = io.BytesIO()
            sf.write(buf, wav, sr, format="WAV", subtype="PCM_16")
            return buf.getvalue(), "f5-tts"
        finally:
            try:
                os.remove(in_path)
            except OSError:
                pass

    with wave.open(io.BytesIO(raw_wav), "rb") as wf:
        sr = wf.getframerate()
        nch = wf.getnchannels()
        sw = wf.getsampwidth()
        frames = bytearray(wf.readframes(wf.getnframes()))

    if sw == 2 and nch == 1:
        samples = list(struct.unpack(f"<{len(frames) // 2}h", frames))
        for sp in spans:
            s0 = max(0, int(sp.get("start_ms", 0) / 1000.0 * sr))
            e0 = min(len(samples) - 1, int(sp.get("end_ms", 0) / 1000.0 * sr))
            if e0 > s0 + 1:
                v0, v1 = samples[s0], samples[e0]
                for i in range(s0, e0 + 1):
                    t = (i - s0) / (e0 - s0)
                    samples[i] = int(v0 * (1.0 - t) + v1 * t)
        out_buf = io.BytesIO()
        with wave.open(out_buf, "wb") as wout:
            wout.setnchannels(1)
            wout.setsampwidth(2)
            wout.setframerate(sr)
            wout.writeframes(struct.pack(f"<{len(samples)}h", *samples))
        return out_buf.getvalue(), "linear-fallback"

    return raw_wav, "passthrough"


class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        mode = "F5-TTS Japanese Ready" if F5_MODEL else f"Fallback Mode ({F5_ERR})"
        html = (
            '<html><body style="background:#1e1f22;color:#dfe1e5;font-family:sans-serif;padding:24px">'
            "<h2>LunaShell Voice Inpaint Server</h2>"
            "<p>Status: <b>Running</b></p>"
            f"<p>Backend: <code>{mode}</code></p>"
            "<p>POST JSON to <code>/inpaint</code>.</p>"
            "</body></html>"
        ).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(html)))
        self.end_headers()
        self.wfile.write(html)

    def do_POST(self):
        if self.path.rstrip("/") != "/inpaint":
            self.send_error(404)
            return
        length = int(self.headers.get("Content-Length", "0"))
        req = json.loads(self.rfile.read(length).decode("utf-8"))
        raw_wav = base64.b64decode(req["wav_base64"])
        out_wav, backend = run_inpaint(raw_wav, req.get("text", ""), req.get("spans", []))
        resp = json.dumps(
            {"wav_base64": base64.b64encode(out_wav).decode("ascii"), "backend": backend}
        ).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(resp)))
        self.end_headers()
        self.wfile.write(resp)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=8765)
    args = p.parse_args()
    try_load_f5()
    print(f"Listening on http://127.0.0.1:{args.port}/inpaint")
    ThreadingHTTPServer(("127.0.0.1", args.port), Handler).serve_forever()
"""";
    }
}