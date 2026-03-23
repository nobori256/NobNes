//==========================================================================
// Ver0.1
//==========================================================================
using UnityEngine;
using System;
using System.Collections;
using System.IO;

//==========================================================================
//	@brief
//==========================================================================
public class NesMain
{
    public class ErrorResult
    {
        public int ErrorType;
        public int ErrorCode;
    }

    // デバッグ用 
    //	static	private FileInfo 		fi = null;
    //	static	private StreamWriter	sw = null;

    public	byte[]					m_RomImage = null;		// ROMイメージそのもの 
	public	NesCPU					m_CPU = null;			// CPU 
	public	NesPPU					m_PPU = null;			// PPU 
	public	NesAPU					m_APU = null;			// APU 

	public	byte					m_MapperNo = 0;			// マッパー番号 
	public	int						m_PrgRomBankCount = 0;	// プログラムバンク個数 
	public	int						m_ChrRomBankCount = 0;	// キャラバンク個数 
	public	byte[,]					m_PadData = new byte[ 2 , (int)NesCPU.PAD.NES_PAD_MAX ];	// 実行機の入力情報 

	public	int						MMCx_SR_SFT = 0;
	public	int						MMCx_SR_TMP = 0x10;
	private	int[]					MMCx_SR_REG = new int[ 4 ];
	public float					m_TimeScale = 1.0f;

    public  ErrorResult             m_ErrorResult = new ErrorResult();
	public	NesMapper				m_Mapper = null;

    //public GameObject		m_VramObj = null;

    public bool Start()
	{
		// NESフォーマットのファイルヘッダからマッパ番号を取得します 
		m_MapperNo = (byte)( ( m_RomImage[ 7 ] & 0xF0 ) | ( ( m_RomImage[ 6 ] & 0xF0 ) >> 4 ) );

		// プログラムバンク(32KByte)の数 
		m_PrgRomBankCount = m_RomImage[ 4 ];

		// キャラバンク(8KByte)の数 
		m_ChrRomBankCount = m_RomImage[ 5 ];

		if( m_ChrRomBankCount == 0 )
		{
			Array.Resize( ref m_RomImage , m_RomImage.Length + 8192);
		}
        Array.Resize(ref m_RomImage, m_RomImage.Length + 16384);

        m_ErrorResult.ErrorType = 0;
        m_ErrorResult.ErrorCode = 0;


        m_CPU = new NesCPU();				// CPU 
		m_PPU = new NesPPU();				// PPU 
		m_APU = new NesAPU();				// PPU 

		// CPU使用前初期化 
		m_CPU.Init( this , m_PPU , m_APU );

		// PPU使用前初期化 
		m_PPU.Init( this , m_CPU , m_RomImage[ 6 ] & 1 );

		// APU使用前初期化 
		m_APU.Init( this , m_CPU );

		// マッパを初期化する 
		switch( m_MapperNo )
		{
			case  0: m_Mapper = new Mapper00(); break;		// NROM 
			case  1: m_Mapper = new Mapper01(); break;		// MMC1 
			case  2: m_Mapper = new Mapper02(); break;		// UxROM 
			case  3: m_Mapper = new Mapper03(); break;      // CNROM 
            case  4: m_Mapper = new Mapper04(); break;       // AxROM 
            case  7: m_Mapper = new Mapper07(); break;		// AxROM 
            case 23: m_Mapper = new Mapper23(); break;		// Konami VRC2 
			case 24: m_Mapper = new Mapper24(); break;      // Konami VRC6 
            case 25: m_Mapper = new Mapper25(); break;      // Konami VRC4 
            case 69: m_Mapper = new Mapper69(); break;		// Gimmik!
            case 73: m_Mapper = new Mapper73(); break;		// Konami VRC3 
            case 89: m_Mapper = new Mapper89(); break;      // 水戸黄門
            case 93: m_Mapper = new Mapper93(); break;      // Sunsoft-2 
            case 118: m_Mapper = new Mapper118(); break;      // Sunsoft-2 
            default:
                m_ErrorResult.ErrorType = -1;
                m_ErrorResult.ErrorCode = m_MapperNo;
                break;
        }
        if (m_Mapper == null)
            return true;
        m_Mapper.Init( this , m_PrgRomBankCount , m_ChrRomBankCount );
        m_Mapper.BankInit();

        // CPUハードリセット 
        m_CPU.Reset();
        return false;
	}

	//==========================================================================
	//	@brief	メインルーチン 
	//			パッドの読み込みとCPU/PPU/APUの1フレーム実行のみです 
	//==========================================================================
	public bool Update()
	{
		NesAPU.SAMPLING_RATE = AudioSettings.outputSampleRate;
		var apu = m_APU;
		int loopCount = 0;

//		while (apu.m_AudioOutBuffer.Count < 1000 && loopCount < 8)
		{
			// 1フレーム分実行（この中で PPU描画、APU音生成が行われる）
			if (m_CPU.Run()) 
			{
				// エラーが発生した場合は終了処理へ
				MainCtrl.instance.RomExit(m_ErrorResult);
				return true; 
			}
			loopCount++;
   		}
		return false;
	}
}
