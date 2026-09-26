using System;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Werewolf.Game
{
    public interface IGameClock { double NowSeconds { get; } }
    public interface IGameRandom { int NextExclusive(int upperBound); }
    public sealed class MonotonicGameClock : IGameClock
    {
        readonly Stopwatch stopwatch = Stopwatch.StartNew();
        public double NowSeconds => stopwatch.Elapsed.TotalSeconds;
    }
    public sealed class CryptoGameRandom : IGameRandom, IDisposable
    {
        readonly RandomNumberGenerator random = RandomNumberGenerator.Create();
        public int NextExclusive(int upperBound)
        {
            if (upperBound <= 0) throw new ArgumentOutOfRangeException(nameof(upperBound));
            uint range = (uint)upperBound;
            uint threshold = (uint)(((ulong)uint.MaxValue + 1UL) % range);
            var bytes = new byte[4];
            uint value;
            do { random.GetBytes(bytes); value = BitConverter.ToUInt32(bytes, 0); }
            while (value < threshold);
            return (int)(value % range);
        }
        public void Dispose() { random.Dispose(); }
    }
}
