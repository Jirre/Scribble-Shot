using JvLib.Data;

namespace JvLib.Pooling.Data.Objects
{
    public partial class PooledObjectConfig
    {
        private static JvLib.Pooling.Data.Objects.PooledObjectConfigs values;
        private static JvLib.Pooling.Data.Objects.PooledObjectConfig p1_Bullet;
        private static JvLib.Pooling.Data.Objects.PooledObjectConfig p2_Bullet;

        public static JvLib.Pooling.Data.Objects.PooledObjectConfigs Values
        {
            get
            {
                if (values == null)
                    values = (JvLib.Pooling.Data.Objects.PooledObjectConfigs)DataRegistry.GetList("bad27b906db59134eb145645cc68b3c3");
                return values;
            }
        }

        public static JvLib.Pooling.Data.Objects.PooledObjectConfig P1_Bullet
        {
            get
            {
                if (p1_Bullet == null && Values != null)
                    p1_Bullet = (JvLib.Pooling.Data.Objects.PooledObjectConfig)Values.GetEntry("ee663bb4c632abe4d814a7536bfcb44f");
                return p1_Bullet;
            }
        }

        public static JvLib.Pooling.Data.Objects.PooledObjectConfig P2_Bullet
        {
            get
            {
                if (p2_Bullet == null && Values != null)
                    p2_Bullet = (JvLib.Pooling.Data.Objects.PooledObjectConfig)Values.GetEntry("688759f8e5ab72f41ba91e2d4ebfc5e6");
                return p2_Bullet;
            }
        }

    }
}

