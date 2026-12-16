using System.Collections.Generic;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class ShakeLimiter
    {
        private readonly struct Level
        {
            public readonly float From, Amplitude, Duration, Cooldown;

            public Level(float from, float amplitude, float duration, float cooldown)
            {
                From = from;
                Amplitude = amplitude;
                Duration = duration;
                Cooldown = cooldown;
            }
        }

        private static readonly Level[] Levels =
        {
            new(0.15f, 0.06f, 0.12f, 0.6f),
            new(0.35f, 0.12f, 0.18f, 0.9f),
            new(0.65f, 0.20f, 0.28f, 1.5f),
        };

        private const float MinGap = 0.35f;
        private const float Window = 3f;
        private const int MaxPerWindow = 4;
        private const float LongRequest = 0.5f;
        private const float LongDuration = 0.45f;
        private const int Heavy = 2;

        private readonly float[] _last = { -99f, -99f, -99f };
        private readonly Queue<float> _recent = new();
        private int _level = -1;
        private float _start = -99f;
        private float _end = -99f;

        public bool Admit(float requested, float requestedDuration, float now, out float amplitude, out float duration)
        {
            amplitude = 0f;
            duration = 0f;

            int level = -1;
            for (int i = 0; i < Levels.Length; i++)
                if (requested >= Levels[i].From)
                    level = i;
            if (level < 0)
                return false;

            bool stronger = level > _level;
            if (now < _end && !stronger)
                return false;
            if (now - _last[level] < Levels[level].Cooldown)
                return false;
            if (now - _start < MinGap && !stronger)
                return false;

            while (_recent.Count > 0 && now - _recent.Peek() > Window)
                _recent.Dequeue();
            if (level < Heavy && _recent.Count >= MaxPerWindow)
                return false;

            amplitude = Levels[level].Amplitude;
            duration = level == Heavy && requestedDuration >= LongRequest ? LongDuration : Levels[level].Duration;

            _level = level;
            _start = now;
            _end = now + duration;
            for (int i = 0; i <= level; i++)
                _last[i] = now;
            _recent.Enqueue(now);
            return true;
        }
    }
}
