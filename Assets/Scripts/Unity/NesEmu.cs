using UnityEngine;
using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using goe.framework.resource;
using UnityEngine.UI;

public class NesEmu : MonoBehaviour
{
    //[DllImport("testDLL")]
    //private static extern void CpMakeTexture(IntPtr pCol, IntPtr pPlt, IntPtr pCrt, IntPtr pColor);


    private GameObject m_MainCtrlObj = null;

    public	String					m_RomName = null;
    public String m_MapperNum = null;
    public float					m_TimeScale = 1.0f;
	public	NesMain					m_NesMain = null;

    private	Texture2D				m_Texture = null;
	private	Color32[]				m_Pixels = null;
	private	GCHandle				m_PixelsHandle;
	private	IntPtr					m_PixelsPtr = IntPtr.Zero;

	private	bool					m_MakeTexture = true;



    //private float[]                 test = new float[(int)NesAPU.PCM_PLAY_OUTRATE];
    //private AudioClip dummy;
    public static NesEmu Load(GameObject parent)
    {
        var obj = ResourceManager.Instanciate(goe.nes.setting.NesDefine.PrefabDir + "NesEmu", parent);
        obj.SetActive(true);
        obj.GetComponent<NesEmu>().m_MainCtrlObj = parent;

        return obj.GetComponent<NesEmu>();
    }

    public void Setup(string filename)
    {
        m_NesMain = new NesMain();

        m_RomName = filename;
        m_NesMain.m_RomImage = BytesLoadFromFile(filename);

        // NESフォーマットのファイルヘッダからマッパ番号を取得します 
        var mapperNum = (byte)((m_NesMain.m_RomImage[7] & 0xF0) | ((m_NesMain.m_RomImage[6] & 0xF0) >> 4));
        Debug.Log("マッパNo. : " + mapperNum);
        m_MapperNum = mapperNum.ToString();


        // 貼り付けるテクスチャを準備します 
        //MeshRenderer meshRenderer = this.gameObject.AddComponent<MeshRenderer>();
        //meshRenderer.material = new Material( Shader.Find( "Diffuse" ) );
        //MeshFilter meshFilter = this.gameObject.AddComponent<MeshFilter>();

        //meshFilter.mesh = new Mesh();
        //Mesh mesh = meshFilter.sharedMesh;
        //mesh.name = "Quad";
        //mesh.vertices = new Vector3[]{
        //          //new Vector3( -128.0f ,  128.0f ,  0 ),
        //          //new Vector3(  128.0f ,  128.0f ,  0 ),
        //          //new Vector3( -128.0f , -128.0f ,  0 ),
        //          //new Vector3(  128.0f , -128.0f ,  0 ),
        //          new Vector3( -0.5f ,  0.5f ,  0 ),
        //          new Vector3(  0.5f ,  0.5f ,  0 ),
        //          new Vector3( -0.5f , -0.5f ,  0 ),
        //          new Vector3(  0.5f , -0.5f ,  0 ),

        //      };
        //mesh.triangles = new int[]{
        //	 0 , 1 , 2 , 1 , 3 , 2 ,
        //};
        //mesh.uv = new Vector2[]{
        //	new Vector3( 0 , 0 ,  0 ),
        //	new Vector3( 1 , 0 ,  0 ),
        //	new Vector3( 0 , 0.875f ,  0 ),
        //	new Vector3( 1 , 0.875f ,  0 ),
        //};
        //mesh.RecalculateNormals();	// 法線の再計算
        //mesh.RecalculateBounds();	// バウンディングボリュームの再計算
        ////mesh.Optimize();

        // 画像を貼るテクスチャを作成 
        m_Texture = new Texture2D( 256 , 256 , TextureFormat.RGBA32 , false );

		// テクスチャの拡大方法をニアレストネイバーに変更
		m_Texture.filterMode = FilterMode.Point;

		// Color32 型の配列としてテクスチャの参照をもらう
		m_Pixels = m_Texture.GetPixels32();

		// GC されないようにする
		m_PixelsHandle = GCHandle.Alloc( m_Pixels , GCHandleType.Pinned );

		// そのテクスチャのアドレスをもらう
		m_PixelsPtr = m_PixelsHandle.AddrOfPinnedObject();


        MainCtrl.instance.m_NesTextureObj.GetComponent<RawImage>().texture = m_Texture;


        //GetComponent<Renderer>().material.mainTexture = m_Texture;
        //Shader shader = Shader.Find("Sprites/Default");
        //GetComponent<Renderer>().material.shader = shader;
   }

    //================================================
    //	@brief 
    //================================================
    private void Start()
	{
        if(m_NesMain.Start())
        {
            MainCtrl.instance.RomExit(m_NesMain.m_ErrorResult);
        }
    }


	//================================================
	//	@brief 更新時処理
	//	@note	
	//================================================
	private void Update()
	{
        // ヘッドフォン付けたら変わることあるんだよね…
        NesAPU.SAMPLING_RATE = AudioSettings.outputSampleRate;

        // 前回のフレームの実行速度係数 
        m_TimeScale = Time.deltaTime / ( 1.0f / 60.0f );
		if( m_TimeScale == 0 )
			m_TimeScale = 1.0f;

		// パッド情報を読み込み、CPUに設定する 
		PadRead();

		// エミュ本体のアップデート 
		if( m_NesMain.Update( m_TimeScale ) )
        {
            MainCtrl.instance.RomExit(m_NesMain.m_ErrorResult);
        }
        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Restart();

        // 作成された画像データからテクスチャを作成 
        if ( m_MakeTexture )
			MakeTexture();
        //sw.Stop();
        //Debug.Log(sw.Elapsed);
    }


    //==========================================================================
    //	@brief	パッド情報を読み込みCPUに設定します 
    //==========================================================================
    public void PadRead()
	{
        if (m_NesMain == null) return;
#if !UNITY_EDITOR
		if( Application.platform == RuntimePlatform.Android && Input.GetKey( KeyCode.Escape ) )
#else
        if (Input.GetKeyDown(KeyCode.Escape))
#endif
        {
            Application.Quit();
            return;
        }

        // 入力情報を初期化 
        for (int cnt = 0; cnt < (int)NesCPU.PAD.NES_PAD_MAX; cnt++)
        {
            m_NesMain.m_PadData[0, cnt] = 0;
            m_NesMain.m_PadData[1, cnt] = 0;
        }
#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IPHONE)
        // エラく単純です。該当のフラグを立てているだけです。
        // 機種に合わせて適宜作成して下さい 
        if (Input.GetKey("return") || Input.GetButton("Start"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_ST] = 1;
        if (Input.GetKey("up") || Input.GetAxis("Vertical") > 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_U] = 1;
        if (Input.GetKey("down") || Input.GetAxis("Vertical") < 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_D] = 1;
        if (Input.GetKey("left") || Input.GetAxis("Horizontal") < 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_L] = 1;
        if (Input.GetKey("right") || Input.GetAxis("Horizontal") > 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_R] = 1;
        if (Input.GetKey("z") || Input.GetButton("Button0"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_A] = 1;
        if (Input.GetKey("x") || Input.GetButton("Button1"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_B] = 1;
        if (Input.GetKey("s") || Input.GetButton("Select"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_SE] = 1;
#else
        // エラく単純です。該当のフラグを立てているだけです。
        // 機種に合わせて適宜作成して下さい 
        if (Input.GetKey("return") || Input.GetButtonDown("Start"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_ST] = 1;
        if (Input.GetKey("up") || Input.GetAxis("AndVertical")>0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_U] = 1;
        if (Input.GetKey("down") || Input.GetAxis("AndVertical")<0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_D] = 1;
        if (Input.GetKey("left") || Input.GetAxis("AndHorizontal") < 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_L] = 1;
        if (Input.GetKey("right") || Input.GetAxis("AndHorizontal") > 0)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_R] = 1;
        if (Input.GetKey("z") || Input.GetButtonDown("Button0") || Input.GetButtonDown("Button2"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_A] = 1;
        if (Input.GetKey("x") || Input.GetButtonDown("Button1"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_B] = 1;
        if (Input.GetKey("s") || Input.GetButtonDown("Select"))
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_SE] = 1;
#endif
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_ST]==1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_ST] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_U] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_U] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_D] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_D] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_L] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_L] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_R] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_R] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_A] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_A] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_B] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_B] = 1;
        if (ButtonCtrl.m_PadData[(int)NesCPU.PAD.NES_PAD_SE] == 1)
            m_NesMain.m_PadData[0, (int)NesCPU.PAD.NES_PAD_SE] = 1;
    }

    //================================================
    //	@brief	unityに転送するテクスチャを作成する 
    //	@note	転送元の画像はNesPPUによって 272x272 の m_Crt256Bmp 配列に256色カラーパレット形式にて格納されている 
    //			エミュではこの中から 256x256 を切り出し、32bitカラーに変換した上でunityのテクスチャとして転送する
    //================================================
    //private byte[] m_TextureRawData = new byte[256 * 256 * 4]; // 画像の生データを格納する配列
    //unsafe public void MakeTexture()
    //{
    //    // アンマネージド配列のメモリ確保
    //    System.IntPtr pCol = Marshal.AllocCoTaskMem(Marshal.SizeOf(256 * 256 * 4));

    //    // 4パレットx(BG+スプライト)x16色 
    //    System.IntPtr pPlt = Marshal.AllocCoTaskMem(Marshal.SizeOf(4 * 2 * 16));
    //    Marshal.Copy((byte[])m_NesMain.m_PPU.m_PaletTbl, 0, pPlt, 4 * 2 * 16);

    //    // m_Crt256Bmp
    //    System.IntPtr pCrt = Marshal.AllocCoTaskMem(Marshal.SizeOf((256 + 16) * (256 + 32)));
    //    Marshal.Copy((byte[])m_NesMain.m_PPU.m_Crt256Bmp, 0, pPlt, (256 + 16) * (256 + 32));

    //    CpMakeTexture(pCol, pCrt, pPlt);
    //    Marshal.Copy(m_TextureRawData, 0, pCrt, 256 * 256 * 3);
    //    m_Texture.LoadRawTextureData(m_TextureRawData);
    //    m_Texture.Apply();
    //    MainCtrl.instance.m_NesTextureObj.GetComponent<RawImage>().texture = m_Texture;

    //    Marshal.FreeCoTaskMem(pCol);
    //    Marshal.FreeCoTaskMem(pPlt);
    //    Marshal.FreeCoTaskMem(pCrt);
    //}
	unsafe public void MakeTexture()
    {
        if (m_NesMain == null) return;
        
        var ppu = m_NesMain.m_PPU;

        fixed (Color32* pColm = &m_Pixels[0])
        {
            Color32* pCol = pColm;
            for (int dotY = 0; dotY < 224; dotY++)
            {
                int offset = (dotY + 16 + 8) * (256 + 16);
                for (int dotX = 0; dotX < 256; dotX++)
                {
                    int pixelIdx = dotX + offset + 8;

                    // --- 元のロジックでベースの色を決定 ---
                    byte colIdx = ppu.m_PaletTbl[ppu.m_Crt256Bmp[pixelIdx]];
                    Color32 finalColor = NesPPU.T_COLOR32[colIdx];

                    // --- デバッグタグによるフィルム合成 ---
                    byte tag = ppu.m_DebugTag[pixelIdx];

                    // BGフィルム（青）を 30% の強さで乗せる
                    if (ppu.m_DebugBgFilter && (tag & 0x80) != 0)
                    {
                        // 合成計算: (元の色 * 0.7) + (デバッグ色 * 0.3)
                        finalColor.r = (byte)(finalColor.r * 0.7f);
                        finalColor.g = (byte)(finalColor.g * 0.7f);
                        finalColor.b = (byte)(finalColor.b * 0.7f + 255 * 0.3f);
                    }

                    // SPRフィルム（赤）を 30% の強さで乗せる
                    if (ppu.m_DebugSprFilter && (tag & 0x40) != 0)
                    {
                        // 合成計算: (現在の色 * 0.7) + (赤 * 0.3)
                        finalColor.r = (byte)(finalColor.r * 0.7f + 255 * 0.3f);
                        finalColor.g = (byte)(finalColor.g * 0.7f);
                        finalColor.b = (byte)(finalColor.b * 0.7f);
                    }

                    *pCol++ = finalColor;
                }
            }
        }

        m_Texture.SetPixels32(m_Pixels);
        m_Texture.Apply();
    }
/*
    unsafe public void MakeTexture()
    {
        if (m_NesMain == null) return;
        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Start();

        //http://pgate1.at-ninja.jp/NES_on_FPGA/nes_ppu.htm
        //http://tips.hecomi.com/entry/2014/01/16/011727
        fixed (Color32* pColm = &m_Pixels[0])
        {
            Color32* pCol = pColm;
            for (int dotY = 0; dotY < 224; dotY++)
            {
                int offset = (dotY + 16 + 8) * (256 + 16);
                for (int dotX = 0; dotX < 256; dotX++)
                {
                    byte col = m_NesMain.m_PPU.m_PaletTbl[m_NesMain.m_PPU.m_Crt256Bmp[dotX + offset + 8]];
                    *pCol++ = NesPPU.T_COLOR32[col];
                }
            }
        }

        //セットして反映させる
        m_Texture.SetPixels32(m_Pixels);
        m_Texture.Apply();
    }
*/

    //================================================
    //	@brief	Unityが演奏中に、データが必要になるとコールされます 
    //	@note	スレッドセーフにしておくこと 
    // http://nakamura001.hatenablog.com/entry/20120724/1343148980
    //================================================
    void OnAudioFilterRead( float[] data , int channels )
	{
        if (m_NesMain == null) return;
        if (m_NesMain.m_APU == null) return;
        if (m_NesMain.m_APU.m_RegData[1] == null) return;

        // 1フレームのサンプル数 
        float sample_per_frame = NesAPU.SAMPLING_RATE / 60.0f;

        // CPUの1サイクルにおけるサンプル数 
        float cycles_per_sample = NesCPU.CPU_CLOCK_PER_FRAME / sample_per_frame;

        // 処理速度に併せて進ませるサイクルを決定する(最短は1スキャンラインのサイクルである113) 
        float timeCycles = cycles_per_sample * m_NesMain.m_APU.m_RegData[ 1 ].m_TimeScale;

		var regData = m_NesMain.m_APU.m_RegData[ 1 ];

		if (m_NesMain.m_Mapper == null)
			return;

        // 波形合成
        if(channels==1)
        {
            for (int sampleNo = 0; sampleNo < data.Length; sampleNo++)
            {
                data[sampleNo] = RenderSample(regData, timeCycles);
                m_NesMain.m_APU.m_RegData[1].m_EventCycles += timeCycles;
            }
        }
        else
        {
            for (int sampleNo = 0; sampleNo < data.Length; sampleNo += channels)
            {
                var param = RenderSample(regData, timeCycles);
                for (int cnum = 0; cnum < channels; cnum++)
                    data[sampleNo+ cnum] = param;
                m_NesMain.m_APU.m_RegData[1].m_EventCycles += timeCycles;
            }
        }
    }

    private float RenderSample( NesAPU.RegData regData,float timeCycles)
    {
        var exSound = m_NesMain.m_Mapper.SoundFunc(regData.m_EventCycles);

        regData.GetEventQue(regData.m_EventCycles);
        regData.OtherCounterFunc(timeCycles);

        float sample0 = regData.RenderWaveSQUARE(0);        // 矩形波1 
        float sample1 = regData.RenderWaveSQUARE(1);        // 矩形波2 
        float sample2 = regData.RenderWaveTRIANGRE() * 2;       // 三角波 
        float sample3 = regData.RenderWaveNOISE();   // ノイズ 
        float sample4 = regData.RenderDPCM();        // DPCM 

        return ((sample0 + sample1 + sample2 + sample3 + sample4) / 5.0f + exSound) / 2.0f;
    }

    //================================================
    //	@brief	Unityが破壊される時にコールされます 
    //================================================
    void OnDestroy()
	{
		m_PixelsHandle.Free();
        m_NesMain.m_RomImage = null;

    }

    //■バイナリ形式でファイルデータを取得する
    static public byte[] BytesLoadFromFile(string argFilePath)
    {
        //■ファイルハンドルの生成
        FileInfo fileHandle = new FileInfo(argFilePath);

        //■ファイルハンドルから読み込み用ファイルストリームを生成
        var readStream = fileHandle.OpenRead();

        //■読み込んだバイナリデータ保持する変数
        byte[] resut = new byte[fileHandle.Length];

        //■ファイルストリームからバイナリデータ取得する
        readStream.Read(resut, 0, (int)(fileHandle.Length));

        //■ファイルストリームを解放する
        readStream.Close();

        //■バイナリデータ返却
        return resut;
    }

    public void DestroyEmu()
    {
        Destroy(gameObject);
    }


    public void LogSave(Byte[] x, string fileName)
    {
      /*  StreamWriter sw; // これがキモらしい
        FileInfo fi;
        // Aplication.dataPath で プロジェクトファイルがある絶対パスが取り込める
        fi = new FileInfo(Application.dataPath + "/Logs/" + fileName + ".csv");
        sw = fi.AppendText();
        for (int i = 0; i < x.Length; i++)
        {
            sw.WriteLine(x[i].ToString());
        }
        sw.Flush();
        sw.Close();*/
    }


}
