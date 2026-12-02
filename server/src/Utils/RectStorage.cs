using System;

namespace KRPC.Utils
{
    sealed class RectStorage : ConfigurationStorageNode
    {
        [Persistent]
        float x;
        [Persistent]
        float y;
        [Persistent]
        float width;
        [Persistent]
        float height;

        public static RectStorage FromTuple (Tuple<float,float,float,float> rect)
        {
            var rectStorage = new RectStorage ();
            rectStorage.x = rect.Item1;
            rectStorage.y = rect.Item2;
            rectStorage.width = rect.Item3;
            rectStorage.height = rect.Item4;
            return rectStorage;
        }

        public Tuple<float,float,float,float> AsTuple ()
        {
            return new Tuple<float,float,float,float> (x, y, width, height);
        }
    }
}
