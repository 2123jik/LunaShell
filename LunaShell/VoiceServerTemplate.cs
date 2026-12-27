namespace LunaShell
{
    internal static class VoiceServerTemplate
    {
        public const string PythonServerScript = @"# LunaShell 本地语音修复推理服务示例 (FastAPI + F5-TTS Speech Infilling)
# 安装: pip install fastapi uvicorn soundfile numpy f5-tts
# 启动: uvicorn voice_inpaint_server:app --host 127.0.0.1 --port 8765
import base64, io, tempfile
import numpy as np
import soundfile as sf
from fastapi import FastAPI
from pydantic import BaseModel

app = FastAPI()

class Span(BaseModel):
    start_ms: float
    end_ms: float

class InpaintRequest(BaseModel):
    wav_base64: str
    text: str
    spans: list[Span]

@app.post('/inpaint')
def inpaint(req: InpaintRequest):
    raw = base64.b64decode(req.wav_base64)
    audio, sr = sf.read(io.BytesIO(raw), dtype='float32')
    if audio.ndim > 1:
        audio = audio.mean(axis=1)

    # TODO: 接入你的 F5-TTS Speech Editing / CosyVoice2 推理管线：
    # 1) 使用 req.text (已由 LunaShell 还原为如 'おちんちん') 作为引导文本
    # 2) 对 req.spans[0].start_ms ~ end_ms 区间执行局部频谱重绘
    # 3) 将修复后的完整或区间音频编码为 WAV 返回:
    out_buf = io.BytesIO()
    sf.write(out_buf, audio, sr, format='WAV', subtype='PCM_16')
    return {
        'wav_base64': base64.b64encode(out_buf.getvalue()).decode('ascii'),
        'is_full_audio': True
    }
";
    }
}