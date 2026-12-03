using System;
using UnityEngine;

namespace KRPC.Utils
{
    static class RectExtensions
    {
        internal static Tuple<float,float,float,float> ToTuple (this Rect rect)
        {
            return new Tuple<float,float,float,float> (rect.x, rect.y, rect.width, rect.height);
        }
    }
}
