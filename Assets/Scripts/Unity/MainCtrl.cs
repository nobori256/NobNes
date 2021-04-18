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
    public Canvas m_RootCanvas = null;

    public Vector2 m_ScreenSize = Vector2.zero;


    private NesEmu m_NesEmu = null;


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

        // サンプリング・レート(ProjectSettingから行うようになりました) 2020/5/1
        //AudioSettings.outputSampleRate = (int)NesAPU.PCM_PLAY_OUTRATE;

        // って書いてあったのにAndroidは変更できねぇじゃねぇか…いろいろ試しても変更できず。現状48kのまま　2020/5/3 TODO:
/*
        AudioConfiguration audio_config = AudioSettings.GetConfiguration();
        audio_config.sampleRate = (int)NesAPU.PCM_PLAY_OUTRATE;
        AudioSettings.Reset(audio_config);
*/
        //var text = AudioSettings.outputSampleRate.ToString();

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
        if (!Directory.Exists(NesDefine.ROM_PATH))
            Directory.CreateDirectory(NesDefine.ROM_PATH);
        if (!Directory.Exists(NesDefine.TMP_PATH))
            Directory.CreateDirectory(NesDefine.TMP_PATH);

        string[] filePaths = Directory.GetFiles(NesDefine.TMP_PATH);
        foreach (string filePath in filePaths)
        {
            File.SetAttributes(filePath, FileAttributes.Normal);
            File.Delete(filePath);
        }

        if (!File.Exists(NesDefine.ROM_PATH + "/" + ronName))
        {
            yield return StartCoroutine(Download(NesDefine.DOWNLOAD_URL, ronName, NesDefine.ROM_PATH));
        }
        ICSharpCode.SharpZipLib.Zip.ZipConstants.DefaultCodePage = System.Text.Encoding.UTF8.CodePage;
        DecompressFilesByCSharpZip(NesDefine.ROM_PATH + "/" + ronName, NesDefine.TMP_PATH);

        m_NesEmu = NesEmu.Load(this.gameObject);
        string result = Path.ChangeExtension(NesDefine.TMP_PATH + "/" + ronName, ".nes");
        m_NesEmu.Setup(result);

        MainCtrl.instance.m_FileViewArea.SetActive(false);
        yield return null;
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
