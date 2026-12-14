// Narration through the Azure AI Speech REST API (text to speech, SSML). One request per sentence, so each subtitle
// gets the exact time of its sentence. The key comes from the environment (COMPLICE_SPEECH_KEY, set in memory by
// make-video.ps1 from az) and is never written anywhere. Results are cached by the hash of their SSML.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';

export const voices = { fr: 'fr-CA-SylvieNeural', en: 'en-CA-ClaraNeural' };
const xmlLang = { fr: 'fr-CA', en: 'en-CA' };
export const sampleRate = 24000;   // riff-24khz-16bit-mono-pcm

const escapeXml = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

export function ssml(text, lang, voice = voices[lang], rate = '-3%') {
  // Initials written with spaces ("C N E S S T") are read letter by letter.
  const body = escapeXml(text).replace(/\b([A-Z](?: [A-Z])+)\b/g,
    m => `<say-as interpret-as="characters">${m.replace(/ /g, '')}</say-as>`);
  return `<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="${xmlLang[lang]}">` +
    `<voice name="${voice}"><prosody rate="${rate}">${body}</prosody></voice></speak>`;
}

const sleep = ms => new Promise(r => setTimeout(r, ms));

// Returns the PCM samples (Int16Array, mono, 24 kHz) of one sentence.
export async function speak(text, lang, cacheDir, options = {}) {
  const doc = ssml(text, lang, options.voice, options.rate);
  const hash = crypto.createHash('sha256').update(doc).digest('hex').slice(0, 16);
  fs.mkdirSync(cacheDir, { recursive: true });
  const cached = path.join(cacheDir, `${hash}.wav`);
  if (!fs.existsSync(cached)) {
    const key = process.env.COMPLICE_SPEECH_KEY;
    const region = process.env.COMPLICE_SPEECH_REGION || 'canadacentral';
    if (!key) throw new Error('COMPLICE_SPEECH_KEY is not set: run tools/video/make-video.ps1, which reads it from Azure.');
    for (let attempt = 1; ; attempt++) {
      const response = await fetch(`https://${region}.tts.speech.microsoft.com/cognitiveservices/v1`, {
        method: 'POST',
        headers: {
          'Ocp-Apim-Subscription-Key': key,
          'Content-Type': 'application/ssml+xml',
          'X-Microsoft-OutputFormat': 'riff-24khz-16bit-mono-pcm',
          'User-Agent': 'complice-video',
        },
        body: doc,
      });
      if (response.ok) { fs.writeFileSync(cached, Buffer.from(await response.arrayBuffer())); break; }
      // The free tier allows 20 requests a minute: wait and try again.
      if ((response.status === 429 || response.status >= 500) && attempt < 8) { await sleep(5000 * attempt); continue; }
      throw new Error(`Speech answered ${response.status} ${response.statusText} for "${text.slice(0, 40)}"`);
    }
  }
  return readWav(cached);
}

export function readWav(file) {
  const buf = fs.readFileSync(file);
  let offset = 12;
  while (offset < buf.length) {
    const id = buf.toString('ascii', offset, offset + 4);
    const size = buf.readUInt32LE(offset + 4);
    if (id === 'data') {
      const data = buf.subarray(offset + 8, offset + 8 + size);
      return new Int16Array(data.buffer.slice(data.byteOffset, data.byteOffset + data.length));
    }
    offset += 8 + size + (size % 2);
  }
  throw new Error(`${file}: no audio data`);
}

export function writeWav(file, samples) {
  const header = Buffer.alloc(44);
  const bytes = samples.length * 2;
  header.write('RIFF', 0); header.writeUInt32LE(36 + bytes, 4); header.write('WAVE', 8);
  header.write('fmt ', 12); header.writeUInt32LE(16, 16); header.writeUInt16LE(1, 20); header.writeUInt16LE(1, 22);
  header.writeUInt32LE(sampleRate, 24); header.writeUInt32LE(sampleRate * 2, 28); header.writeUInt16LE(2, 32); header.writeUInt16LE(16, 34);
  header.write('data', 36); header.writeUInt32LE(bytes, 40);
  fs.writeFileSync(file, Buffer.concat([header, Buffer.from(samples.buffer, samples.byteOffset, bytes)]));
}

// Trims the silence the voice leaves before and after a sentence (below about -50 dBFS), keeping a few ms.
export function trimSilence(samples, keepMs = 40) {
  const threshold = 100;
  let start = 0, end = samples.length - 1;
  while (start < samples.length && Math.abs(samples[start]) < threshold) start++;
  while (end > start && Math.abs(samples[end]) < threshold) end--;
  const keep = Math.round(sampleRate * keepMs / 1000);
  return samples.subarray(Math.max(0, start - keep), Math.min(samples.length, end + keep));
}
