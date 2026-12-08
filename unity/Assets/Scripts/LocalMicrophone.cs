#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes
{
    internal sealed class LocalMicrophone
    {
        private const int WindowFrames = 1024;
        private const float StaleLevelTime = .35f, CaptureTimeout = 1.25f;
        private const float InitialRetryDelay = .55f, MaxRetryDelay = 4;
        private AudioClip clip;
        private string device, profile;
        private float[] buffer;
        private readonly List<float> quiet = new List<float>();
        private readonly List<float> comfortable = new List<float>();
        private float quietDb, fullDb, elapsed, lastSample, retryAt, retryDelay;
        private int position = -1;
        private bool receivedSamples, calibrated, calibrating;
        public bool Active { get; private set; }
        public bool Ready => Active && clip != null && receivedSamples && calibrated;
        public float Level { get; private set; }
        public string Status { get; private set; } = "未启用";

        public void Toggle(float now)
        {
            if (Active) { Stop(); return; }
            Active = true;
            device = profile = null;
            calibrated = false;
            retryDelay = InitialRetryDelay;
            StartCapture(now);
        }

        private void StartCapture(float now)
        {
            var devices = Microphone.devices;
            if (devices.Length == 0)
            {
                Retry(now, "未找到麦克风，等待连接");
                return;
            }
            // Keep the same microphone when it returns. If it is gone, use the current default.
            if (Array.IndexOf(devices, device) < 0) device = devices[0];
            try
            {
                Microphone.GetDeviceCaps(device, out int minimum, out int maximum);
                int rate = AudioSettings.outputSampleRate;
                if (rate <= 0) rate = 44100;
                if (minimum > 0) rate = Math.Max(rate, minimum);
                if (maximum > 0) rate = Math.Min(rate, maximum);
                clip = Microphone.Start(device, true, 1, rate);
            }
            catch (Exception error) when (error is UnityException || error is ArgumentException)
            {
                // The device may have gone away between enumeration and opening.
                clip = null;
            }
            if (clip == null || clip.samples < WindowFrames)
            {
                ReleaseCapture();
                Retry(now, "麦克风暂不可用，正在重连");
                return;
            }
            buffer = new float[WindowFrames * clip.channels];
            Level = 0;
            lastSample = now;
            position = -1;
            receivedSamples = false;
            string deviceProfile = "EchoesUnity.Mic.1." + device;
            if (profile != deviceProfile)
            {
                profile = deviceProfile;
                quietDb = PlayerPrefs.GetFloat(profile + ".quiet", 0);
                fullDb = PlayerPrefs.GetFloat(profile + ".full", 0);
                calibrated = quietDb < 0 && fullDb > quietDb + 6 && fullDb <= 0;
            }
            if (!calibrated) Calibrate();
            Status = "正在连接麦克风";
        }

        public void Calibrate()
        {
            if (!Active || clip == null) return;
            calibrated = false;
            calibrating = true;
            Level = elapsed = 0;
            quiet.Clear();
            comfortable.Clear();
            Status = "安静 2 秒";
        }

        public void Update(float now, float dt)
        {
            if (!Active) return;
            if (clip == null)
            {
                if (now >= retryAt) StartCapture(now);
                return;
            }
            if (TryRead())
            {
                receivedSamples = true;
                lastSample = now;
                retryDelay = InitialRetryDelay;
                ProcessSamples(dt);
                return;
            }
            float staleFor = now - lastSample;
            if (staleFor >= CaptureTimeout || staleFor >= StaleLevelTime && !RecordingStillActive())
            {
                ReleaseCapture();
                Retry(now, "麦克风断开，正在重连");
                return;
            }
            if (receivedSamples && staleFor >= StaleLevelTime)
            {
                receivedSamples = false;
                Level = 0;
                Status = "麦克风暂时无信号";
            }
        }

        private bool TryRead()
        {
            try
            {
                int cursor = Microphone.GetPosition(device);
                if (cursor < 0 || cursor == position || (position < 0 && cursor < WindowFrames)) return false;
                if (cursor == 0 && !Microphone.IsRecording(device)) return false;
                position = cursor;
                return clip.GetData(buffer, (cursor + clip.samples - WindowFrames) % clip.samples);
            }
            catch (Exception error) when (error is UnityException || error is ArgumentException)
            {
                return false;
            }
        }

        private bool RecordingStillActive()
        {
            try { return Microphone.IsRecording(device); }
            catch (Exception error) when (error is UnityException || error is ArgumentException) { return false; }
        }

        private void Retry(float now, string status)
        {
            Status = status;
            retryAt = now + retryDelay;
            retryDelay = Math.Min(MaxRetryDelay, retryDelay * 2);
        }

        private void ProcessSamples(float dt)
        {
            double mean = 0, squared = 0;
            foreach (float sample in buffer) { mean += sample; squared += sample * sample; }
            mean /= buffer.Length;
            float db = (float)(10 * Math.Log10(Math.Max(1e-10, squared / buffer.Length - mean * mean)));
            if (calibrating)
            {
                elapsed += dt;
                if (elapsed < 2) { quiet.Add(db); Status = "安静 " + Mathf.CeilToInt(2 - elapsed) + " 秒"; }
                else if (elapsed < 5)
                {
                    if (elapsed > 2.3f) comfortable.Add(db);
                    Status = "舒适哼声 " + Mathf.CeilToInt(5 - elapsed) + " 秒";
                }
                else FinishCalibration();
                return;
            }
            if (!calibrated)
            {
                Status = "未测出明显音量变化，请重试";
                return;
            }
            float normalized = Mathf.Clamp01((db - quietDb) / (fullDb - quietDb));
            float target = normalized * normalized * (3 - 2 * normalized);
            Level += (target - Level) * (1 - Mathf.Exp(-dt / (target > Level ? .14f : .28f)));
            Status = "实时音量 " + Mathf.RoundToInt(Level * 100) + "%";
        }

        private void FinishCalibration()
        {
            calibrating = false;
            if (quiet.Count > 0 && comfortable.Count > 0)
            {
                quiet.Sort();
                comfortable.Sort();
                quietDb = Mathf.Clamp(quiet[(int)((quiet.Count - 1) * .9f)] + 6, -75, -15);
                float hummed = comfortable[(int)((comfortable.Count - 1) * .7f)];
                fullDb = Mathf.Min(0, quietDb + (hummed - quietDb) / .72f);
                if (hummed >= quietDb + 8 && hummed <= quietDb + (fullDb - quietDb) * .8f)
                {
                    PlayerPrefs.SetFloat(profile + ".quiet", quietDb);
                    PlayerPrefs.SetFloat(profile + ".full", fullDb);
                    PlayerPrefs.Save();
                    calibrated = true;
                    return;
                }
            }
            Status = "未测出明显音量变化，请重试";
        }

        private void ReleaseCapture()
        {
            if (clip != null)
            {
                try { Microphone.End(device); }
                catch (Exception error) when (error is UnityException || error is ArgumentException) { }
                UnityEngine.Object.Destroy(clip);
            }
            clip = null;
            buffer = null;
            receivedSamples = calibrating = false;
            Level = 0;
        }

        public void Stop()
        {
            Active = false;
            ReleaseCapture();
            Status = "未启用";
        }
    }
}
#endif
