using goe.nes.setting;
using ICSharpCode.SharpZipLib.Zip;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;


public class MainCtrl : MonoBehaviour
{
    [SerializeField]
    public GameObject m_ScrollWindowObj = null;
    public ScrollWindow m_ScrollWindowScr = null;
    public GameObject m_ScrollBar = null;

    public GameObject m_FileViewArea = null;
    public GameObject m_FileSelectButton = null;
    public GameObject m_OptionButton = null;

    public GameObject m_MessageDialog = null;
    public Text m_MessageDialogText = null;

    public GameObject m_NesTextureObj = null;
    public GameObject m_ChrDebugObj = null;
    public GameObject m_VramDebugObj = null;

    public Canvas m_RootCanvas = null;

    public Vector2 m_ScreenSize = Vector2.zero;


    private NesEmu m_NesEmu = null;
//	private bool m_IsLoading = false;

    private static MainCtrl _instance;
    public static MainCtrl instance
    {
        get
        {
            return _instance;
        }
    }

    void Awake()
    {
        _instance = this;
    }


    // Start is called before the first frame update
    void Start()
    {
        // 60フレーム固定 
        Application.targetFrameRate = 60;

        PlayerPrefs.SetInt("UnitySelectMonitor", 0);

        Time.fixedDeltaTime = 1.0f / Application.targetFrameRate;

        var rectTransform = m_RootCanvas.GetComponent<RectTransform>();
        m_ScreenSize = rectTransform.rect.size;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void RomLoad(String ronName)
    {
 //       if (m_IsLoading || m_NesEmu != null) return;

//    	m_IsLoading = true;
        RomExit(null);
        StartCoroutine(onClick(ronName));

    }
    public void RomExit(NesMain.ErrorResult errorCode)
    {
        var code = 0;
        var type = 0;
        var flag = false;

        if (errorCode != null)
        {
            code = errorCode.ErrorCode;
            type = errorCode.ErrorType;
            flag = true;
        }
        if (m_NesEmu != null)
            m_NesEmu.DestroyEmu();
//            Destroy(m_NesEmu.gameObject);
        m_NesEmu = null;

        if(flag)
        {
            switch(type)
            {
                case -1:
                    m_MessageDialogText.text = "Mapper is not supported.(" + code + ")";
                    break;
                case -2:
                    m_MessageDialogText.text = "undefined instruction.("+ code + ")";
                    break;
            }
            m_MessageDialog.SetActive(true);
        }
        else
        {
            MainCtrl.instance.m_FileViewArea.SetActive(true);
        }
    }

    public IEnumerator onClick(String ronName)
    {
		string ext = Path.GetExtension(ronName).ToLower();
        string loadFilePath = "";

        if (ext == ".nes")
        {
            // nesファイルの場合：TMP_PATHにあるものとする
            loadFilePath = Path.Combine(NesDefine.TMP_PATH, ronName);
            
            // もしTMPになければROMを探す（一応のセーフティ）
            if (!File.Exists(loadFilePath) && File.Exists(Path.Combine(NesDefine.ROM_PATH, ronName)))
            {
                loadFilePath = Path.Combine(NesDefine.ROM_PATH, ronName);
            }
        }
        else if (ext == ".zip")
        {
            // zipファイルの場合：ROM_PATHにあるものとする
            string zipPath = Path.Combine(NesDefine.ROM_PATH, ronName);

            // ローカルになければダウンロード
            if (!File.Exists(zipPath))
            {
                yield return StartCoroutine(Download(NesDefine.DOWNLOAD_URL, ronName, NesDefine.ROM_PATH));
            }

            // TMPを掃除して解凍
            ClearTmpDirectory();
            ICSharpCode.SharpZipLib.Zip.ZipConstants.DefaultCodePage = System.Text.Encoding.UTF8.CodePage;
            DecompressFilesByCSharpZip(zipPath, NesDefine.TMP_PATH);

            // 解凍されたnesファイルのパスを特定（zip名と同じnesファイルと仮定）
            loadFilePath = Path.ChangeExtension(Path.Combine(NesDefine.TMP_PATH, ronName), ".nes");
        }

        // ロード実行
        if (File.Exists(loadFilePath))
        {
            m_NesEmu = NesEmu.Load(this.gameObject);
            m_NesEmu.Setup(loadFilePath);
            MainCtrl.instance.m_FileViewArea.SetActive(false);
        }
        else
        {
            Debug.LogError("ROM file not found: " + loadFilePath);
        }
//		m_IsLoading = false;
        yield return null;
    }

// ファイル削除処理をメソッド化して整理
    private void ClearTmpDirectory()
    {
        string[] filePaths = Directory.GetFiles(NesDefine.TMP_PATH);
        foreach (string filePath in filePaths)
        {
            File.SetAttributes(filePath, FileAttributes.Normal);
            File.Delete(filePath);
        }
    }

    //================================================
    //	@brief	
    //================================================
    private IEnumerator Download(string url, string filename, string savePath)
    {
        var uri = new Uri(url + "/" + filename);
        Debug.Log(uri);
        yield return null;

        var www = Html.Instance.GET(uri.AbsoluteUri);
        while (!www.isDone)
            yield return null;

        File.WriteAllBytes(savePath + "/" + filename, www.bytes);
    }
    // CSharpZip によるファイル/ディレクトリの解凍
    // zipFileName : ZIP ファイル名（フルパス可）
    // dirName     : 解凍先のディレクトリ名
    private void DecompressFilesByCSharpZip(string zipFileName, string dirName)
    {
        var fastZip = new FastZip();
        fastZip.CreateEmptyDirectories = true;
        fastZip.RestoreAttributesOnExtract = false;
        fastZip.RestoreDateTimeOnExtract = true;

        fastZip.ExtractZip(zipFileName, dirName, FastZip.Overwrite.Prompt, new FastZip.ConfirmOverwriteDelegate(fastZip_ConfirmOverwrite), null, null, true);
    }
    // 解凍先に同名ファイルが存在するときの処理を実行するデリゲート
    // 上書きするとき true、しないとき false を返す
    private bool fastZip_ConfirmOverwrite(string fileName)
    {
        return true;
    }

    public void onDialogButtonClick()
    {
        m_MessageDialog.SetActive(false);
        MainCtrl.instance.m_FileViewArea.SetActive(true);
    }

    public void onFileViewWindouReturnButtonClick()
    {
        MainCtrl.instance.m_FileViewArea.SetActive(false);
    }

    public void onOptionButtonClick()
    {

    }
}
