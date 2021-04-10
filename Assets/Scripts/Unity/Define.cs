using UnityEngine;
using System.Collections;
using goe.framework.setting;

namespace goe.nes.setting
{
    public class NesDefine : Define
    {
        public static string PrefabDir = "Prefabs/";

        // ファイルパス
#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IPHONE)
        public static string CASH_PATH = System.IO.Directory.GetCurrentDirectory().Replace('\\', '/') + "/cache";
#else
		public static string CASH_PATH = Application.temporaryCachePath;
#endif
        public static string ROM_PATH = CASH_PATH + "/roms";
        public static string TMP_PATH = CASH_PATH + "/tmps";

        public static string DOWNLOAD_URL = "http://nobori256.sakura.ne.jp/Roms";

    }
}