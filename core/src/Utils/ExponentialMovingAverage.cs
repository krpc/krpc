using System;
using System.Diagnostics;

namespace KRPC.Utils
{
    sealed class ExponentialMovingAverage
    {
        double value;
        readonly double w;

        readonly Stopwatch timer;
        double lastUpdate;

        public ExponentialMovingAverage (double meanLifetime)
        {
            w = meanLifetime;
            timer = Stopwatch.StartNew ();
            lastUpdate = timer.ElapsedSeconds ();
        }

        public float Update (float newValue)
        {
            var time = timer.ElapsedSeconds ();
            var timeDiff = time - lastUpdate;
            lastUpdate = time;
            var alpha = 1d - Math.Exp (-timeDiff / w);
            value = alpha * newValue + (1d - alpha) * value;
            return (float)value;
        }

        public void Reset ()
        {
            value = 0d;
            lastUpdate = timer.ElapsedSeconds ();
        }

        public float Value {
            get { return (float)value; }
        }
    }
}
