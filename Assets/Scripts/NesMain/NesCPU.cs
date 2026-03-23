//==========================================================================
//	NESCPU 
//		・	6502のコア部分です 
//			命令数が少ないこともあって、理解はさほど難しいものではありませんが、
//			きっちりと作り込む必要があります。
//			とは言え、実はバクや解釈にミスがあっても以外にそこそこ動いたりします。
//
//		・6502 
//			ファミコンのコアCPUです。詳細な説明はwikiに委ねます。
//			元々はAppleIIに搭載されたCPUでしたが、ファミコンでは10進数演算等の命令が削除され、サウンド機能を追加したものを使用したそれは、正式には「RP2A03」と呼びます。
//			レジスタは Aレジスタ,Xレジスタ,Yレジスタ,スタックポインタ,ステータスレジスタ,プログラムカウンタ の6つ。
//			命令は約60種。32KByteのROM、2KbyteのRAM
//
//
//		・エミュレータって 
//			大まかに言って、CPUエミュレーションとは、本来のCPUが持つ機能・挙動をなぞることです。
//			命令とメモリとレジスタ、そしてその実行にかかる時間、その全てをきちんとトレースしなければなりません。
//
//			バイナリデータを仮想CPUに渡すと、仮想CPUはバイナリの特定の位置(NESフォーマットでは決まっている。「リセット」参照)からデータの読み込みを開始します。
//			例えば最初のバイナリが 
//			A9 05 ………
//			だった場合、
//
//			LDA			#$05
//
//			というアセンブラの命令として解釈します。
//			これはAレジスタに0x05という直値を代入するという命令です。
//			この直値を指定する方法を「イミディエートアドレッシング」と呼び、6502では命令コードとして0xA9が割り当てられています。
//			本ソース内で0xA9で検索すると
//
//			//	 0xA9 LDA	[N:0:0:0:0:0:Z:0] Immediate 2,2 
//
//			という一文がヒットすると思います、
//			これは 「0xA9 とは Immediate の LDA 命令で、2バイトで構成されており、処理に2クロック消費する」という意味です。
//			また、NフラグとZフラグが変化することも記述してあります。
//			NフラグはNegativeの略で、演算結果が負数、つまり第7ビットが立っている時に1になるフラグです。
//			実機にはこのフラグ群が8個存在しており、エミュレータにも実際に変数として存在しています。
//			今回は5を代入しているので、Nフラグは立ちません。ここで「立たない」という結果も反映する必要があることに注意してください。
//			もうひとつはZフラグ。これはZeroFlagの略で、演算結果が0だった時に立つフラグです。
//			これも同様、今回は5を代入しているので、Zフラグは立ちません。フラグは0になる必要があります。
//
//			では上記のアセンブラをC風に記述すると
//
//			{
//				Aレジスタ = 5;
//				if( ( Aレジスタ & 0x80 ) != 0 )
//					Nフラグ = 1;
//				else
//					Nフラグ = 0;
//				if( Aレジスタ == 0x00 )
//					Zフラグ = 1;
//				else
//					Zフラグ = 0;
//
//				バイナリデータの参照位置 += 2;
//				サイクル += 2;
//			}
//
//			と表すことができます。
//			「バイナリデータの参照位置」とは、実際の命令を参照している位置（ポインタ）とも言え、通常はプログラムカウンタ(PC)と呼びます。
//			当然本エミュレータでも 「REG_PC」 という 16bit の変数として存在しています。
//			サイクルとは、その命令を実行するのにかかった時間です。
//			エミュレータではCPUの演算速度もエミュレートすることで、実機での処理落ち等も忠実に再現します。
//			ファミコンではCPUのクロック数は 1.79MHzですから、上記 LDA命令 だけを実行する場合、 1790000 / 2サイクル で 一秒間に 約895,000回 実行できる計算になります。
//			1フレームでは 約14900回 ですね。
//			つまるところエミュレータとは、これらの解釈を全ての命令において忠実に実行していくという地味～な作業の積み重ねとなります。
//
//		・ 6502のバグやトラップ
//			//--
//			データシートには記述されていない仕様や、 記述と異なる部分が存在します。 これらのトラップはNESのCPUにも存在します。
//			ジャンプサブルーチン命令（JSR）によってスタックに格納する復帰アドレスは、 次の命令の一つ前のアドレス（JSRの最後のバイト）であり、 リターンサブルーチン命令（RTS）によってインクリメントします。
//			状態レジスタスタックプッシュ命令（PHP） によってスタックに格納する状態フラグでは、ブレイクフラグをセットしています。
//			DフラグはRESETや割り込みによってセットやクリアすることはありません。
//			間接ジャンプ命令（JMP）においてページ（256バイト境界）をまたぐ間接アドレス指定は失敗します。 例として、$03FFと$0400にそれぞれジャンプ先アドレスの下位バイト、 上位バイトが格納されている場合、下位バイトは正しくフェッチされますが、 上位バイトは$0300からフェッチされます。
//			ブレイク割り込み（BRK）中にさらに割り込みが発生した場合、 ブレイク割り込みを無視します。
//			全てのクロックにおいて、常に外部アクセスが発生します。 これはデータフェッチやストアが必要ないときでも発生します。 例えばインクリメント命令（INC）において演算サイクルの時にごみデータをストアします。 このごみデータはストアサイクルにおいて正しい演算結果で上書きします。
//			仕様書には記載されていない命令（Undocumented instruction）が存在します。
//			http://pgate1.at-ninja.jp/NES_on_FPGA/nes_cpu.htm より抜粋 
//			//--
//
//		・ リセット
//			//--
//			６５０２はシステムリセット後，割り込み禁止フラグ（I フラグ)を１にセットし，
//			ブレイクコマンドフラグ（B フラグ)を０にクリアします．その後メモリ空間の
//			$FFFC 番地の１バイトをプログラムカウンタ(以後ＰＣ)の下位８ビットに，
//			また $FFFD 番地の１バイトをＰＣの上位８ビットにロードし，プログラムの実行を 開始します．
//			例えば，$FFFC 番地の値が $00，$FFFD 番地の値が $C0 であれば， リセット時のＰＣの値は $C000 になり，
//			ここがシステムリセット直後に実行される プログラムの先頭になります．
//			http://www.geocities.jp/team_zero_three/6502/ より抜粋 
//			//--
//
//		・ 参考 
//			http://www.geocities.jp/team_zero_three/6502/#index
//			http://www.geocities.jp/team_zero_three/6502/
//==========================================================================

//==========================================================================
// Ver0.1
//==========================================================================
using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;

/*
変数名loopyのものは先駆者であるloopyさんのものを流用しています。
*/

//==========================================================================
//	@brief
//==========================================================================
public class NesCPU
{
	public class Historys
	{
		public Historys()
		{
		}
		public Historys( ushort _addr , byte _value )
		{
			addr = _addr;
			value = _value;
			flag = false;
		}
		public	ushort		addr;
		public	byte		value;
		public	bool		flag;

	}
	public List<Historys> 	m_History = new List<Historys>();


	public static ushort	NMI_VECTOR = 0xFFFA;
	public static ushort	RESET_VECTOR = 0xFFFC;
	public static ushort	IRQ_VECTOR = 0xFFFE;

	// マスタークロック	 : (236,250 / 11) KHz = 約 21.48 MHz 
	public static float		MASTER_CLOCK = 236250000.0f / 11.0f;

	// CPUクロック 約 1.79 MHz( 1789772.7272727272727272727272727 ) 
	public static float		CPU_CLOCK = MASTER_CLOCK / 12.0f;

	// 1秒の画面更新回数 
	public static float		FILL_RATE = 59.94f;

	// 1回の画面更新内に使えるCPUクロック 29.8KHz ( 29859.404859404859404859404859393 ) 
	public static float		CPU_CLOCK_PER_FRAME = CPU_CLOCK / FILL_RATE;

	public static int		CRT_ON_SCREEN_SCANLINE = 8;
	public static int		CRT_OFF_SCREEN_SCANLINE = 232;
	public static int		CRT_VBLANK_START = 243;
	public static int		CRT_VBLANK_END = 262+2;
	public static float		CPU_CYCLE_DEF = 113.666666f;
//	public static int		CPU_CYCLE_DEF = 113;

	public static ushort		REG_PPUCTRL1 = 0x2000;					// PPU制御レジスタ1 
		public static byte			REG_PPUCTRL1_VBRANK		= 0x80;			// VBlank時にNMI割込を発生	0:オフ, 1:オン 
		public static byte			REG_PPUCTRL1_MASTER		= 0x40;			// PPU選択?	0:マスター, 1:スレーブ 
		public static byte			REG_PPUCTRL1_SPRSIZE	= 0x20;			// スプライトサイズ 0:8x8 1:8x16 
		public static byte			REG_PPUCTRL1_BGBASE		= 0x10;			// BG用キャラクタテーブルベース	0:0x0000, 1:0x1000 
		public static byte			REG_PPUCTRL1_SPRBASE	= 0x08;			// スプライト用キャラクタテーブルベース	0:0x0000, 1:0x1000 
		public static byte			REG_PPUCTRL1_VRAMINC	= 0x04;			// VRAMアクセス時のアドレス増加値	0:1byte, 1:32byte  
		public static byte			REG_PPUCTRL1_MAINSCR	= 0x03;			// メインスクリーンアドレス 00:0x2000,01:0x2400,10:0x2800,11:0x2C00 

	public static ushort		REG_PPUCTRL2		= 0x2001;			// PPU制御レジスタ2 
		public static byte			REG_PPUCTRL2_SPRENABLE	= 0x10;			// スプライト表示ON/OFF 
		public static byte			REG_PPUCTRL2_BGENABLE	= 0x08;			// BG表示ON/OFF 
		public static byte			REG_PPUCTRL2_SPRMASK	= 0x04;			// 画面左端8ピクセルのスプライトを表示 0:クリップ, 1:表示 
		public static byte			REG_PPUCTRL2_BGMASK		= 0x02;			// 面左端8ピクセルのBGを表示 0:クリップ, 1:表示 

	public static ushort		REG_PPUSTATUS		= 0x2002;			// PPUステータスレジスタ 
		public static byte			REG_PPUSTATUS_VBLANK	= 0x80;			// スクリーンの描画状況 0:スキャンライン描画中 1:0:スキャンライン描画中 
		public static byte			REG_PPUSTATUS_SPRHIT	= 0x40;			// 描画スキャンラインの0番スプライトヒット 0:ヒットせず, 1:ヒット 
		public static byte			REG_PPUSTATUS_SCANSPR	= 0x20;			// 描画スキャンラインのスプライト横並び数 0:8個以下, 1:9個以上 
		public static byte			REG_PPUSTATUS_VRAM		= 0x10;			// VRAM状態 0:書き込み可能,1:書き込み不可 

	public static ushort		REG_PPUSPRADR		= 0x2003;			// スプライトアドレスレジスタ 
	public static ushort		REG_PPUACCESS		= 0x2004;			// スプライトアクセスレジスタ 
	public static ushort		REG_SCROLL			= 0x2005;			// スクロールレジスタ 
	public static ushort		REG_VRAMADDR		= 0x2006;			// VRAMアドレスレジスタ 
	public static ushort		REG_VRAMACCESS		= 0x2007;			// VRAMに対してデータ読み込み、データ書き込みを行います。 
	public static ushort		REG_SPRDMA			= 0x4014;
	public static ushort		REG_APUCTRL			= 0x4015;
	public static ushort		REG_JOYPAD1			= 0x4016;
	public static ushort		REG_JOYPAD2			= 0x4017;

	//==========================================================================
	//	@brief	ステータス・レジスタ 
	//	@note	ステータス・レジスタは本来boolだが、速度稼ぎのためにint型としている 
	//			恐らくGETよりもSETの方が頻度が高いと想定し、セットにかかるコストを抑えている 
	//			具体的にはセット時には生の値を入れ、取得時に実際の値を返す 
	//==========================================================================
	public static int		N_FLAG = 0x80;
	public static int		V_FLAG = 0x40;
	public static int		R_FLAG = 0x20;
	public static int		B_FLAG = 0x10;
	public static int		D_FLAG = 0x08;
	public static int		I_FLAG = 0x04;
	public static int		Z_FLAG = 0x02;
	public static int		C_FLAG = 0x01;

	public byte				STA_P
	{
		get
		{
			return (byte)( ( STA_N << 7 ) | ( STA_V << 6 ) | ( STA_R << 5 ) | ( STA_B << 4 ) | ( STA_D << 3 ) | ( STA_I << 2 ) | ( STA_Z << 1 ) | STA_C );
		}
		set
		{
			m_StaN = value & N_FLAG;
			m_StaV = value & V_FLAG;
			m_StaR = 1;
			m_StaB = value & B_FLAG;
			m_StaD = value & D_FLAG;
			m_StaI = value & I_FLAG;
			m_StaZ = value & Z_FLAG;
			m_StaC = value & C_FLAG;
		}
	}

	private int				m_StaN = 0;
	public int				STA_N
	{
		get { return ( ( m_StaN & N_FLAG ) == 0 )? 0:1; }
		set { m_StaN = value; }
	}

	private int				m_StaV = 0;
	public int				STA_V
	{
		get { return ( ( m_StaV & V_FLAG ) == 0 )? 0:1; }
		set { m_StaV = value; }
	}
	private int				m_StaR = 1;
	public int				STA_R
	{
		get { return ( ( m_StaR & R_FLAG ) == 0 )? 0:1; }
		set { m_StaR = value; }
	}

	private int				m_StaB = 0;
	public int				STA_B
	{
		get { return ( ( m_StaB & B_FLAG ) == 0 )? 0:1; }
		set { m_StaB = value; }
	}
	private int				m_StaD = 0;
	public int				STA_D
	{
		get { return ( ( m_StaD & D_FLAG ) == 0 )? 0:1; }
		set { m_StaD = value; }
	}
	private int				m_StaI = 0;
	public int				STA_I
	{
		get { return ( ( m_StaI & I_FLAG ) == 0 )? 0:1; }
		set { m_StaI = value; }
	}

	private int				m_StaZ = 0;
	public int				STA_Z
	{
		get { return m_StaZ; }
		set { m_StaZ = ( (value & 0xFF) == 0 ) ? 1 : 0; }
	}

	private int				m_StaC = 0;
	public int				STA_C
	{
		get { return ( ( m_StaC & C_FLAG ) == 0 )? 0:1; }
		set { m_StaC = value; }
	}



	//==========================================================================
	//	6502基本レジスタ 
	//==========================================================================
	public byte				REG_A = 0;							// アキュームレータ 
	public byte				REG_X = 0;							// Xレジスタ 
	public byte				REG_Y = 0;							// Yレジスタ
	public byte				REG_SP = 0;							// スタックポインタ(6502は256しかない!) 
	public ushort			REG_PC = 0;							// プログラムカウンタ(ファミコンはデフォでは65kのROMしか扱えない!) 



	//==========================================================================
	//	パッド情報 
	// @note	
	//			キー入力は$4016(１コン)、$4017(２コン)レジスタにて拾いますが、１アクセスで取得できるのは１ボタンのみの情報であり、 
	//			該当のレジスタにアクセスする度に、参照するボタンが更新される仕様です。
	//			つまり最初の１回目のアクセスではAボタンの押下情報が取得でき、以下B→SELECT→START→上→下→左→右と状態を参照するボタンが更新されていきます。 
	//			最後に右ボタンの情報を取得した後は取得ボタンは変更されません。
	//			また、一度取得したボタン情報は保持されているため、実際の押下状態に関わらず同じ値が返されるので初期化する必要があります。
	//			NESでは$4016レジスタに1を書きこんだ後0を書き込むことでパッド入力をリセットします 
	//==========================================================================
	public enum PAD
	{
		NES_PAD_A = 0 ,
		NES_PAD_B ,
		NES_PAD_SE ,
		NES_PAD_ST ,
		NES_PAD_U ,
		NES_PAD_D ,
		NES_PAD_L ,
		NES_PAD_R ,

		NES_PAD_MAX ,
	}

	public int[]			G_PadReadNo = new int[ 2 ];							// 現在読み進んでいるボタン位置 
	public byte[,]			m_PadData = new byte[ 2 , (int)PAD.NES_PAD_MAX ];	// ボタン情報 



	//==========================================================================
	//	その他 
	//==========================================================================
	public bool				m_RegVramAddrFlag = false;			// REG_VRAMADDRの上位/下位アドレス切り替えフラグ 
	public ushort			m_RegVramAddr = 0;					// REG_VRAMADDRの値 
	public int[]			m_BankOffset = new int[ 16 ];		// バンク切り替え用オフセット 
	public byte				m_CpuRegSprAddr = 0;

	public ushort			m_BgCellOffset = 0;
	public ushort			m_SprCellOffset = 0;
	public ushort			m_BgVramOffset = 0;
	public ushort			m_SprVramOffset = 0;

	//==========================================================================
	// CPUサイクル 出典)http://hkpr.info/nemu/
	// マスタークロック	 : (236,250 / 11) KHz = 約 21.48 MHz
	// CPU クロック		 : 236,250 / 11 / 12  = 約  1.79 MHz
	// 1 秒間の画面更新数   : 59.94 回
	// NTSC 走査線数		: 525 本 (262.5 本)
	// (60 Hz で画面更新するため、ノンインターレス表示時の
	//  有効な線数は走査線の 1 / 2)
	// [NTSC 有効走査線	  : 485 本 (242.5 本)]
	// ファミコンの縦解像度 : 224
	// 
	// 1 回の画面更新内に使える
	// CPU のクロック数	 : 1.79.. / 59.94 = 約 29.8 KHz
	// 1 ラインの描画完了までに使える
	// CPU のクロック数	 : 29.8.. / 262.5 = 約 113 Hz( 0.113750113 )
	// 最初のラインの描画から, V-Blank 開始までにかかる
	// CPU のクロック数	 : 113..  * 224   = 25480.0254800254...
	//==========================================================================
	public int		CPU_CYCLE = 0;
	public void AddCpuCycle( int Cycle )
	{
		CPU_CYCLE += Cycle;
	}

	// CPUメモリマップ 
	// ファミコンのメモリマップである0x0000～0x10000迄の領域があるが、0x8000～0xFFFFは本エミュでは実際には使用されない 
	// この領域は実際にはバンク切り替えROM対応の為に、実際の参照領域は別になるからである 
	private byte[]			m_Mem = new byte[ 0x10000 ];

	// 未定義エラーが発生したかどうか 
	private static int		m_Error = 0;

	// 現在の走査ライン 
	public int				m_ScanLine = 0;

	// V-BLANKが発生したかどうか 
	public bool				m_VBlank = false;

	// 命令キャッシュ(PCから3byte分を保持) 
	private byte			m_Imm0 = 0;
	private byte			m_Imm1 = 0;
	private byte			m_Imm2 = 0;

	// PPU 
	public NesMain			m_NES = null;
	public NesPPU			m_PPU = null;
	public NesAPU			m_APU = null;

	// スクロール値 
	public byte				loopy_x = 0;							// 3-bit subtile x-offset
	public ushort			loopy_v = 0;							// vram address -- used for reading/writing through $2007
	public ushort			loopy_w = 0;							// vram address -- used for reading/writing through $2007
	public ushort			loopy_t = 0;							// temp vram address

	private byte			m_VramReadBuf = 0;

	private bool			m_IrqReq = false;
	public bool				IrqReq
	{
		get { return m_IrqReq; }
		set { m_IrqReq = value; }
	}
	public bool				m_ApuIrqReq = false;	// フレームカウンタによるIRQ
	public bool				m_DpcmIrqReq = false;	// DPCM再生終了によるIRQ

	public void Init( NesMain _nes , NesPPU _ppu , NesAPU _apu )
	{
		m_NES = _nes;
		m_PPU = _ppu;
		m_APU = _apu;
		m_BankOffset[6] = m_NES.m_RomImage.Length - 0x2000;
		m_BankOffset[7] = m_NES.m_RomImage.Length - 0x1000;
		m_Error = 0;
	}

	//================================================
	//	
	//================================================
	//	ファミコンのプログラム部は、実は32kしかありません 
	//	これはプログラム部の最大サイズが32kに限定されるということです。 
	//	2Mだの3MだののROMを扱うためには、何らかの工夫が必要となります。 
	//	ファミコンではこの32kの領域を8k毎に4つの領域に切り分け、 
	//	この領域単位で中身を入れ替えることで大容量を実現しました。
	//	これをバンク切り替えといいます。 
	//	入れ替えるだけなので、同時に存在できる当然最大サイズは32kのままです。 
	//	バンク切り替えの一般的な作法としては、ROM領域に適当な数値を書き込むことで領域を切り替えるという仕様になっています。 
	//	プログラム的な言い方をすると、
	//		romdata0[ X ][ 0x2000 ] // $8000～
	//		romdata1[ X ][ 0x2000 ] // $A000～
	//		romdata2[ X ][ 0x2000 ] // $C000～
	//		romdata3[ X ][ 0x2000 ] // $E000～
	//	↑プログラムがこんな配列になってるイメージだと捉えやすいかも 
	public void SetPrgBank( int BankNo0 , int BankNo1 , int BankNo2 , int BankNo3 )
	{
		m_BankOffset[  8 ] = BankNo0 * 0x2000 + 16 + 0x0000;
		m_BankOffset[  9 ] = BankNo0 * 0x2000 + 16 + 0x1000;
		m_BankOffset[ 10 ] = BankNo1 * 0x2000 + 16 + 0x0000;
		m_BankOffset[ 11 ] = BankNo1 * 0x2000 + 16 + 0x1000;
		m_BankOffset[ 12 ] = BankNo2 * 0x2000 + 16 + 0x0000;
		m_BankOffset[ 13 ] = BankNo2 * 0x2000 + 16 + 0x1000;
		m_BankOffset[ 14 ] = BankNo3 * 0x2000 + 16 + 0x0000;
		m_BankOffset[ 15 ] = BankNo3 * 0x2000 + 16 + 0x1000;
	}

	public void SetPrgBank( int ProgramNo , int BankNo )
	{
		m_BankOffset[ ProgramNo * 2 + 8 ] = BankNo * 0x2000 + 16 + 0x0000;
		m_BankOffset[ ProgramNo * 2 + 9 ] = BankNo * 0x2000 + 16 + 0x1000;
	}


	public void SetPrgBank4K( int ProgramNo , int BankNo )
	{
		m_BankOffset[ ProgramNo + 8 ] = BankNo * 0x1000 + 16;
	}
	public void SetPrgBank8K(int ProgramNo, int BankNo)
	{
		m_BankOffset[ProgramNo + 8] = BankNo * 0x2000 + 16 + 0x0000;
		m_BankOffset[ProgramNo + 9] = BankNo * 0x2000 + 16 + 0x1000;
	}
	public void SetPrg8KBank(int ProgramNo, int BankNo)
	{
		m_BankOffset[ProgramNo*2+0] = BankNo * 0x2000 + 16 + 0x0000;
		m_BankOffset[ProgramNo*2+1] = BankNo * 0x2000 + 16 + 0x1000;
	}
	public void SetPrgBank16K(int ProgramNo, int BankNo)
	{
		m_BankOffset[ProgramNo*2+0] = ( BankNo * 2 + 0 ) * 0x2000 + 16 + 0x0000;
		m_BankOffset[ProgramNo*2+1] = ( BankNo * 2 + 0 ) * 0x2000 + 16 + 0x1000;
		m_BankOffset[ProgramNo*2+2] = ( BankNo * 2 + 1 ) * 0x2000 + 16 + 0x0000;
		m_BankOffset[ProgramNo*2+3] = ( BankNo * 2 + 1 ) * 0x2000 + 16 + 0x1000;
	}



	//================================================
	//	CPUリセット 
	//================================================
	public void Reset()
	{
		// 恐らく本物はクリアしていない 
		REG_A = 0;
		REG_X = 0;
		REG_Y = 0;
		REG_SP = 0xFF;

		// ６５０２はシステムリセット後，割り込み禁止フラグ（I フラグ)を１にセットし，
		// ブレイクコマンドフラグ（B フラグ)を０にクリアします．その後メモリ空間の
		// $FFFC 番地の１バイトをプログラムカウンタ(以後ＰＣ)の下位８ビットに，
		// また $FFFD 番地の１バイトをＰＣの上位８ビットにロードし，プログラムの実行を 開始します．
		// 例えば，$FFFC 番地の値が $00，$FFFD 番地の値が $C0 であれば， リセット時のＰＣの値は $C000 になり，
		// ここがシステムリセット直後に実行される プログラムの先頭になります．
		// 参考)http://www.geocities.jp/team_zero_three/6502/ 

		STA_N = 0;
		STA_V = 0;
		STA_R = R_FLAG;
		STA_B = 0;
		STA_D = 0;
		STA_I = I_FLAG;
		STA_Z = 0;
		STA_C = 0;

		REG_PC = Read16( RESET_VECTOR );
	}



	//================================================
	//	メモリの値を取得 
	//================================================
	public byte Read08( ushort addr )
	{
		// プログラムROM 
		// Mapper69 ギミック等では0x6000番地も使用されているようだ
		if ( addr >= 0x6000 )
		{
			return m_NES.m_RomImage[ ( addr & 0x0FFF ) + m_BankOffset[ addr >> 12 ] ];
		}

		// RAM (0x0800-0x1FFFは0x0000-0x07FFのミラー) 
		else if( addr < 0x2000 )
			return m_Mem[ addr & 0x07FF ];

		// I/Oポート (PPU) 
		else if( addr < 0x4000 )
		{
			byte		value;

			addr = (ushort)( ( addr & 0x0007 ) + 0x2000 );

			if( addr == REG_PPUSTATUS )
			{
				// 1. 書き込み順序フラグをリセット
				m_RegVramAddrFlag = false;
				
				// 2. loopy_w（書き込みラッチ）を明示的にリセット
				loopy_w = 0; 

				value = m_Mem[ addr ];

				// 3. V-Blankフラグ（bit7）をクリア
//				// TODO:スプライトゼロヒットのクリアは資料によってまちまち 
				m_Mem[ REG_PPUSTATUS ] &= (byte)( ~REG_PPUSTATUS_VBLANK );
			}

			/*
			// PPUメモリデータ 
			else if( addr == REG_VRAMACCESS )
			{
				// $2006によって指定されたPPUメモリアドレスから読む 
				// アクセスの度にスプライトメモリアドレスはインクリメント($2000のビット2によって+=1、+=32)する 
				value = m_PPU.Read( m_RegVramAddr );
//		Debug.Log( "0x" + m_RegVramAddr.ToString( "X4" ) + " , 0x" + value.ToString( "X2" ) );

				if( ( m_Mem[ REG_PPUCTRL1 ] & REG_PPUCTRL1_VRAMINC ) != 0 )
				{
					loopy_v += 32;
					m_RegVramAddr += 32;
				}
				else
				{
					loopy_v +=  1;
					m_RegVramAddr += 1;
				}
			}
			*/
			// PPUメモリデータ 
			else if( addr == REG_VRAMACCESS )
			{
				// --- 【重要：実機仕様】$2007の読み出しは1回分遅延する ---
				// まずは前回のバッファ値を戻り値の候補にする
				byte valueOut = m_VramReadBuf;

				// 実際にPPUメモリから値を読み出す（ReadExは副作用のない読み出し関数）
				byte realVramValue = m_PPU.ReadEx( m_RegVramAddr );

				if( m_RegVramAddr >= 0x3F00 )
				{
					// パレット領域 ($3F00-$3FFF) は遅延なしで即座に返る
					valueOut = realVramValue;
					// ただし、バッファには「パレットの下にあるネームテーブルの値」が格納される仕様
					m_VramReadBuf = m_PPU.ReadEx((ushort)(m_RegVramAddr - 0x1000));
				}
				else
				{
					// 通常領域は現在の値をバッファに格納し、次回に備える
					m_VramReadBuf = realVramValue;
				}

				// VRAMアドレスをインクリメント（$2000のbit2により1または32）
				if( ( m_Mem[ REG_PPUCTRL1 ] & REG_PPUCTRL1_VRAMINC ) != 0 )
				{
					m_RegVramAddr += 32;
				}
				else
				{
					m_RegVramAddr += 1;
				}
				
				// loopy_v (描画用レジスタ) も同期させる
				loopy_v = m_RegVramAddr;

				return valueOut;
			}
			else
				value = m_Mem[ addr ];

			return value;
		}
		else if( addr == REG_APUCTRL )
		{
			// APU の状態を返す
			return m_APU.m_RegData[ 0 ].ReadStatus();
		}
		else if( addr == REG_JOYPAD1 )
		{
			int value = m_PadData[ 0 , G_PadReadNo[ 0 ] ];
			G_PadReadNo[ 0 ] += 1;
			if( G_PadReadNo[ 0 ] >= (int)PAD.NES_PAD_MAX )
				G_PadReadNo[ 0 ] -= 1;
			return (byte)value;
		}
		else if( addr == REG_JOYPAD2 )
		{
			int value = m_PadData[ 1 , G_PadReadNo[ 1 ] ];
			G_PadReadNo[ 1 ] += 1;
			if( G_PadReadNo[ 1 ] >= (int)PAD.NES_PAD_MAX )
				G_PadReadNo[ 1 ] -= 1;
			return (byte)value;
		}
		return m_Mem[ addr ];
	}



	ushort Read16( ushort addr )
	{
		// Mapper69 ギミック等では0x6000番地も使用されているようだ
		if( addr >= 0x6000 )
		{
			int offset = ( addr & 0x0FFF ) + m_BankOffset[ addr >> 12 ];
			return (ushort)( m_NES.m_RomImage[ offset ] + ( m_NES.m_RomImage[ offset + 1 ] << 8 ) );
		}
		return (ushort)( m_Mem[ addr ] + ( m_Mem[ addr + 1 ] << 8 ) );
	}

	ushort Read16Zero( ushort addr )
	{
		return (ushort)( m_Mem[ addr & 0xFF ] + ( m_Mem[ ( addr + 1 ) & 0xFF ] << 8 ) );
	}

	public void Write08( ushort addr , byte value )
	{
		if( ( addr >= 0x2000 ) && ( addr <= 0x3FFF ) )
		{
			addr = (ushort)( 0x2000 + ( addr & 0x0007 ) );

			if( addr == REG_PPUCTRL1 )
			{
				m_Mem[ addr ] = value;

				// 背景とスプライトのセル読み込みオフセットを更新
				m_BgVramOffset = (ushort)( ( ( value & REG_PPUCTRL1_BGBASE ) != 0 )? 0x1000:0000 );
				m_BgCellOffset = (ushort)( ( ( value & REG_PPUCTRL1_BGBASE ) != 0 )? 0x0100:0000 );
				m_SprVramOffset = (ushort)( ( ( value & REG_PPUCTRL1_SPRBASE ) != 0 )? 0x1000:0000 );
				m_SprCellOffset = (ushort)( ( ( value & REG_PPUCTRL1_SPRBASE ) != 0 )? 0x0100:0000 );
				m_PPU.RegReset();

				// --- 【重要：実機仕様】loopy_t の更新 ---
				// $2000の下位2bit（名前テーブル選択）は loopy_t の bit10,11 に反映される
				// t: ...BA.. ........ = d: ......BA
				loopy_t = (ushort)( (loopy_t & 0xF3FF) | ( ( value & 0x03 ) << 10 ) );
			}
			else if( addr == REG_SCROLL )
			{
				if( m_RegVramAddrFlag == false )
				{
					// t:0000000000011111=d:11111000
					loopy_t = (ushort)( ( loopy_t & 0xFFE0 ) | ( value >> 3 ) );

					// x=d:00000111
					loopy_x = (byte)( value & 0x07 );

					m_RegVramAddrFlag = true;
				}
				else
				{
#if false
					追記：2010/2/2

					>ＰＰＵステータスレジスタ＄２００２を読んだ時、
					>ＶＢＡＬＮＫ中、かつＮＭＩ発生フラグが０であれば、ネームテーブルのバンクは
					>勝手に０に切り替わる。

					有名どころのエミュソースや、国内各種解説サイトでは書かれていることもあるこれ、実は大嘘。

					ラスタースキャン時にBGの参照元アドレスを計算するが、実は$2000のビット0,1は参照されない。
					内部では$2005及び$2006のレジスタは相互に共有しており、$2005の値は実は$2006そのもの。
					ラスタースキャンの際$2005/$2006で設定されたアドレスをインクリメントしつつ、
					そのアドレスを参照元アドレスとして描画していく。
					（ただし、$2007のアクセスで自動インクリメントされるレジスタは$2006の２回目の書き込みで生成されるコピーです）

					NESの仕様でV-BLANK外で$2006に書き込みを行うと、描画が乱れる理由はこのため。
					V-BLANK終了時、固定画面のBGにも関わらず、$2005のスクロール位置を再設定するのは、
					この内部の値が変化してくため。
					NES後期には、$2006に直接値を指定することにより、ラスター分割＋Vスクロールを実現するようになった。

					この件はloopyというアメリカ人が権威であり、世の中のNESエミュの、この描画部分に関しては、
					大概この人のロジックの派生。
#endif
					// t: CBA..HG FED..... = d: FEDCBA.. (粗いYスクロール)
					// t: .CBA.... ........ = d: .....CBA (細かいYスクロール)
					loopy_t = (ushort)((loopy_t & 0x8FFF) | ((value & 0x07) << 12));
					loopy_t = (ushort)((loopy_t & 0xFC1F) | ((value & 0xF8) << 2));

					m_RegVramAddrFlag = false;
				}
			}

			// VRAMアドレスレジスタ 
			else if( addr == REG_VRAMADDR )
			{
				// $2007を経由してPPUメモリへ書き込む16ビットアドレスを指定する。 
				// 上位8ビット、下位8ビットの順に書き込む。 
				if( m_RegVramAddrFlag == false )
				{
					// t: .FEDCBA ........ = d: ..FEDCBA (上位6ビットをセット、bit14は0)
					loopy_t = (ushort)((loopy_t & 0x00FF) | ((value & 0x3F) << 8));

					m_RegVramAddrFlag = true; // ラッチを切り替える ($2005と共有！)
				}
				else
				{
					// t: ........ HGFEDCBA = d: HGFEDCBA
					loopy_t = (ushort)((loopy_t & 0xFF00) | value);

					// 2回目の書き込みが完了した瞬間に、一時レジスタ(t)が現在のアドレス(v)にコピーされる
					loopy_v = loopy_t;

					// 元のアドレス変数も更新
					m_RegVramAddr = loopy_v;

					m_RegVramAddrFlag = false; // ラッチを戻す
				}
			}

			// VRAMアクセスレジスタ 
			else if( addr == REG_VRAMACCESS )
			{
				// $2006によって指定されたPPUメモリアドレスへデータを書き込む。 
				m_PPU.Write( m_RegVramAddr , value );

				// 書き込む度にスプライトメモリアドレスはインクリメントする
				int inc = ( ( Read08( REG_PPUCTRL1 ) & REG_PPUCTRL1_VRAMINC ) != 0 ) ? 32 : 1;
				m_RegVramAddr += (ushort)inc;

				// loopy_v も同期
				loopy_v = m_RegVramAddr;
			}

			// スプライトアドレスレジスタ 
			else if( addr == REG_PPUSPRADR )
			{
				m_CpuRegSprAddr = value;
			}
			// スプライトアクセスレジスタ 
			else if( addr == REG_PPUACCESS )
			{
				m_PPU.SprWrite( m_CpuRegSprAddr , value );
				m_CpuRegSprAddr++;
			}

			else
				m_Mem[ addr ] = (byte)value;
		}

		else if( ( ( addr >= 0x4000 ) && ( addr <= 0x4013 ) ) || ( addr == 0x4015 ) || ( addr == 0x4017 ) )
		{
			m_APU.AddEvent( CPU_CYCLE , addr , value );
		}

		// スプライトＤＭＡ 
		else if( addr == REG_SPRDMA )
		{
			m_PPU.Dma( (ushort)( value << 8 ) );
			AddCpuCycle( 514 );
		}
		else if( addr == REG_JOYPAD1 )
		{
			// 0ビット目が「Strobe（ストロボ）フラグ」
			int strobe = value & 1;

			if( strobe == 1 )
			{
				// ストロボが1の間は、読み込みポインタを常に先頭（Aボタン）に固定し続ける
				G_PadReadNo[ 0 ] = 0;
				G_PadReadNo[ 1 ] = 0;
			}
			else
			{
				// 1から0に変化した瞬間に、その時点の最新のパッド入力を固定する
				// ※本来はここでNesMainの入力状態をm_PadDataにコピーするのが実機に近い挙動
				for( int cnt=0 ; cnt<(int)PAD.NES_PAD_MAX ; cnt++ )
				{
					m_PadData[ 0 , cnt ] = m_NES.m_PadData[ 0 , cnt ];
					m_PadData[ 1 , cnt ] = m_NES.m_PadData[ 1 , cnt ]; // 2コンも同様
				}
			}
		}
		else if (addr >= 0x8000)
		{
			m_NES.m_Mapper.BankChange(addr, value);
		}
		else if (addr >= 0x6000)
		{
			m_NES.m_RomImage[(addr & 0x0FFF) + m_BankOffset[addr >> 12]] = (byte)value;
		}

		else
		{
			m_Mem[ addr ] = (byte)value;
		}
	}

	//================================================
	//	イミディエイト・アドレス取得 
	//		・上位アドレスとして$00、下位アドレスとして2番目のバイトを使用し実効アドレスとする 
	//		・【IM8】の8bit値をAにロード 
	//================================================
	private ushort GetImmediate()
	{
		return (ushort)( REG_PC + 1 );
	}

	//================================================
	//	ゼロページ・アドレス取得 
	//		・上位アドレスとして$00、下位アドレスとして2番目のバイトを使用し実効アドレスとする 
	//		・【IM8】の8bit値 
	//================================================
	private ushort GetZeropage()
	{
		return (ushort)m_Imm1;
	}

	//================================================
	//	ゼロページ・インデックス・アドレス取得 
	//		・上位アドレスとして$00、下位アドレスとして2番目のバイトにインデックスレジスタXを加算した値を実効アドレスとする 
	//		・【IM8 + X】の8bit値をAにロード 
	//	note:
	//		第１オペランドが示すゼロページへのアドレスに X レジスタの値を加算したものを最終的なメモリアドレスとします (実効アドレス(effective address)という)． 
	//		例えば ADC <$10,X で，X の値が $20 の場合は， ゼロページの $30 番地の値を A に加える命令になります．
	//		X レジスタの値を加算した結果 実効アドレスが $FF を超えた場合，繰り上がった桁は無視されます．
	//		例えば ADC <$FF,X で，X が $01 だった場合は，実効アドレスは $00 となり，従って ゼロページの $00 番地の値が A レジスタに加算されます．
	//================================================
	private ushort GetZeropageX()
	{
		return (byte)( m_Imm1 + REG_X );
	}

	//================================================
	//	ゼロページ・インデックス・アドレス取得 
	//		・上位アドレスとして$00、下位アドレスとして2番目のバイトにインデックスレジスタYを加算した値を実効アドレスとする 
	//		・【IM8 + Y】の8bit値を取得 
	//	note:
	//		第１オペランドが示すゼロページへのアドレスに Y レジスタの値を加算したものを最終的なメモリアドレスとします (実効アドレス(effective address)という)． 
	//		例えば ADC <$10,Y で，Y の値が $20 の場合は， ゼロページの $30 番地の値を A に加える命令になります．
	//		Y レジスタの値を加算した結果 実効アドレスが $FF を超えた場合，繰り上がった桁は無視されます．
	//		例えば ADC <$FF,Y で，Y が $01 だった場合は，実効アドレスは $00 となり，従って ゼロページの $00 番地の値が A レジスタに加算されます．
	//================================================
	private ushort GetZeropageY()
	{
		return (byte)( m_Imm1 + REG_Y );
	}

	//================================================
	//	アブソリュート・アドレス取得 
	//		2番目のバイトを下位アドレス、3番目のバイトを上位アドレスとして実効アドレスとする 
	//		【IM16】の8bit値をAにロード 
	//================================================
	private ushort GetAbs()
	{
		return (ushort)( m_Imm1 + ( m_Imm2 << 8 ) );
	}

	//================================================
	//	アブソリュート・インデックス・アドレス取得 
	//		2番目のバイトを下位アドレス、3番目のバイトを上位アドレスとして、このアドレスにインデックスレジスタＸを加算（16）したものを実効アドレスとする 
	//		【IM16 + X】の8bit値をAにロード 
	//================================================
	private ushort GetAbsX()
	{
		return (ushort)( m_Imm1 + ( m_Imm2 << 8 ) + REG_X );
	}

	//================================================
	//	アブソリュート・インデックス・アドレス取得 
	//		2番目のバイトを下位アドレス、3番目のバイトを上位アドレスとして、このアドレスにインデックスレジスタＹを加算（16）したものを実効アドレスとする 
	//		【IM16 + Y】の8bit値をAにロード 
	//================================================
	private ushort GetAbsY()
	{
		return (ushort)( m_Imm1 + ( m_Imm2 << 8 ) + REG_Y );
	}

	//================================================
	//	インデックス・インダイレクト・アドレス取得 (Indirect, X) / LDA (IM8, X) 
	//		・8bitイミディエートにＸを足した値を実行アドレスとする 
	//		・【【IM8 + X】の16bit値】の8bit値をAにロード  
	//	note:
	//		第１オペランドにＸレジスタの値を加算した値(繰り上がりは無視する)はゼロページのアドレスを示しますが 
	//		実効アドレスはこのゼロページのアドレスが示す２バイトになります．例えば ADC [$80,X] は、 
	//		ゼロページの $80+X および $81+X 番地からの２バイトが示すアドレスの値 を A に加算する命令です。 
	//		 = $80 だった場合，実効アドレスはＣＰＵアドレス $0000 からの２バイトになります。 
	//		出典)http://www.geocities.jp/team_zero_three/6502/ 
	//================================================
	private ushort GetIndexIndirectX()
	{
		return Read16Zero( (byte)( m_Imm1 + REG_X ) );
	}

	//================================================
	//	インダイレクト・インデックス・アドレス取得 (Indirect), Y / LDA (IM8), Y 
	//		D8が示すゼロページからの２バイト＋Ｙを実行アドレスとする 
	//		【【IM8】の16bit値 + Y】の8bit値を取得 
	//	note:
	//		第１オペランドはゼロページのアドレスを示しますが，
	//		実効アドレスはこの ゼロページのアドレスからの２バイトにＹレジスタの値を加えた値になります．
	//		例えば ADC [$80],Y は，ゼロページの $80 および $81 番地からの２バイトに Y レジスタの値 を加えたアドレスが示す値を A に 加算する命令です．
	//================================================
	private ushort GetIndirectIndexY()
	{
		return (ushort)( Read16( m_Imm1 ) + REG_Y );
	}



	//================================================
	//	スタックにプッシュ(8bit) 
	//================================================
	void PUSH_SP( byte value )
	{
		Write08( (ushort)( REG_SP + 0x0100 ) , value );
		REG_SP -= 1;
	}

	//================================================
	//	スタックにプッシュ(16bit) 
	//================================================
	void PUSH_SP16( ushort value )
	{
		Write08( (ushort)( REG_SP + 0x0100 ) , (byte)( value >> 8 ) );
		REG_SP -= 1;
		Write08( (ushort)( REG_SP + 0x0100 ) , (byte)value );
		REG_SP -= 1;
	}

	//================================================
	//	スタックからポップ(8bit) 
	//================================================
	byte POP_SP()
	{
		REG_SP += 1;
		return Read08( (ushort)( REG_SP + 0x0100 ) );
	}


	//================================================
	//	スタックからポップ(16bit) 
	//================================================
	ushort POP_SP16()
	{
		REG_SP += 2;
		return (ushort)( Read08( (ushort)( 0x0100 + ( REG_SP - 1 ) ) ) + ( Read08( (ushort)( 0x0100 + REG_SP ) ) << 8 ) );
	}



	//================================================
	//	LDA	[N:0:0:0:0:0:Z:0] 
	//		メモリをAにロードします 
	//================================================
	private void __LDA( ushort addr )
	{
		REG_A = Read08( addr );
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	LDX	[N:0:0:0:0:0:Z:0] 
	//		メモリをXにロードします 
	//================================================
	private void __LDX( ushort addr )
	{
		REG_X = Read08( addr );
		STA_N = REG_X;
		STA_Z = REG_X;
	}

	//================================================
	//	LDY	[N:0:0:0:0:0:Z:0] 
	//		メモリをYにロードします 
	//================================================
	private void __LDY( ushort addr )
	{
		REG_Y = Read08( addr );
		STA_N = REG_Y;
		STA_Z = REG_Y;
	}

	//================================================
	//	STA	[0:0:0:0:0:0:0:0] 
	//	 	Aからメモリにストアします 
	//================================================
	private void __STA( ushort addr )
	{
		Write08( addr , REG_A );
	}

	//================================================
	//	STX	[0:0:0:0:0:0:0:0] 
	//	 	Xからメモリにストアします 
	//================================================
	private void __STX( ushort addr )
	{
		Write08( addr , REG_X );
	}

	//================================================
	//	STX	[0:0:0:0:0:0:0:0] 
	//	 	Xからメモリにストアします 
	//================================================
	private void __STY( ushort addr )
	{
		Write08( addr , REG_Y );
	}

	//================================================
	//	 TAX	[N:0:0:0:0:0:Z:0]
	//	 	AをXへコピーします 
	//================================================
	private void __TAX()
	{
		REG_X = REG_A;
		STA_N = REG_X;
		STA_Z = REG_X;
	}

	//================================================
	//	 TAY	[N:0:0:0:0:0:Z:0]
	//	 	AをYへコピーします 
	//================================================
	private void __TAY()
	{
		REG_Y = REG_A;
		STA_N = REG_Y;
		STA_Z = REG_Y;
	}

	//================================================
	//	 TSX	[N:0:0:0:0:0:Z:0]
	//	 	SをXへコピーします(フラグは変化する) 
	//================================================
	private void __TSX()
	{
		REG_X = REG_SP;
		STA_N = REG_X;
		STA_Z = REG_X;
	}

	//================================================
	//	 TXA	[N:0:0:0:0:0:Z:0]
	//	 	XをAへコピーします 
	//================================================
	private void __TXA()
	{
		REG_A = REG_X;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	 TXS	[N:0:0:0:0:0:Z:0]
	//	 	XをSへコピーします(フラグは変化しない！) 
	//================================================
	private void __TXS()
	{
		REG_SP = REG_X;
	}

	//================================================
	//	 TYA	[N:0:0:0:0:0:Z:0]
	//	 	YをAへコピーします 
	//================================================
	private void __TYA()
	{
		REG_A = REG_Y;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ADC	[N:V:0:0:0:0:Z:C] 
	//		(A + メモリ + キャリーフラグ) を演算して結果をAへ返します 
	//================================================
	private void __ADC( ushort addr )
	{
		int data = Read08(addr);
		int value = REG_A + data + STA_C;

		// Vフラグ: 「同じ符号同士を足したのに、結果の符号が変わった」場合にセット
		STA_V = (((REG_A ^ value) & (data ^ value) & 0x80) != 0) ? 1 : 0;

		// Cフラグ: 8ビット（255）を超えたらキャリー
		STA_C = (value > 0xFF) ? 1 : 0;

		REG_A = (byte)value;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	AND	[N:0:0:0:0:0:Z:0] 
	//		Aとメモリを論理AND演算して結果をAへ返します 
	//================================================
	private void __AND( ushort addr )
	{
		REG_A &= Read08( addr );
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ASL	[N:0:0:0:0:0:Z:C] 
	//		Aを左へシフトします 
	//================================================
	private void __ASL()
	{
		STA_C = ( ( REG_A & 0x80 ) != 0 )? C_FLAG:0;
		REG_A <<= 1;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ASL	[N:0:0:0:0:0:Z:C] 
	//		メモリを左へシフトします 
	//================================================
	private void __ASL( ushort addr )
	{
		int value = Read08( addr );
		STA_C = ( ( value & 0x80 ) != 0 )? C_FLAG:0;
		value <<= 1;
		STA_N = value;
		STA_Z = value;
		Write08( addr , (byte)value );
	}

	//================================================
	//	BIT	[N:V:0:0:0:0:Z:0] 
	//	Aとvalueをビット比較演算します 
	//	note:
	//		BIT命令を実行すると、アドレッシングモードにより異なる方法で取得されたメモリのアドレスから1バイト読み込み、
	//		その値の6ビット目と7ビット目をそれぞれV, Sフラグにセットします。
	//		そして、その値とAレジスタとのビット積を取り、この値が0ならゼロフラグをセットます。
	//		出典)http://d.hatena.ne.jp/D_Rascal/20120219/1329655173
	//================================================
	private void __BIT( ushort addr )
	{
		int value = Read08( addr );
		STA_Z = REG_A & value;
		STA_V = value & 0x40;
		STA_N = value & 0x80;
	}

	//================================================
	//	CMP	[N:0:0:0:0:0:Z:C] 
	//		Aとメモリを比較演算します 
	//================================================
	private void __CMP( ushort addr )
	{
		int value = REG_A - Read08( addr );
		STA_C = ( ( value >> 8 ) & C_FLAG ) ^ C_FLAG;
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	CPX	[N:0:0:0:0:0:Z:C] 
	//		Xとメモリを比較演算します 
	//================================================
	private void __CPX( ushort addr )
	{
		int value = REG_X - Read08( addr );
		STA_C = ( ( value >> 8 ) & C_FLAG ) ^ C_FLAG;
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	CPY	[N:0:0:0:0:0:Z:C] 
	//		Yとメモリを比較演算します 
	//================================================
	private void __CPY( ushort addr )
	{
		int value = REG_Y - Read08( addr );
		STA_C = ( ( value >> 8 ) & C_FLAG ) ^ C_FLAG;
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	DEC	[N:0:0:0:0:0:Z:0] 
	//		メモリをデクリメントします 
	//================================================
	private void __DEC( ushort addr )
	{
		int value = Read08( addr );
		value -= 1;
		Write08( addr , (byte)value );
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	DEX	[N:0:0:0:0:0:Z:0] 
	//		Xをデクリメントします 
	//================================================
	private void __DEX()
	{
		REG_X -= 1;
		STA_N = REG_X;
		STA_Z = REG_X;
	}

	//================================================
	//	DEY	[N:0:0:0:0:0:Z:0] 
	//		Yをデクリメントします 
	//================================================
	private void __DEY()
	{
		REG_Y -= 1;
		STA_N = REG_Y;
		STA_Z = REG_Y;
	}

	//================================================
	//	EOR	[N:0:0:0:0:0:Z:0] 
	//		Aとメモリを論理XOR演算して結果をAへ返します 
	//================================================
	private void __EOR( ushort addr )
	{
		REG_A ^= Read08( addr );
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	INC	[N:0:0:0:0:0:Z:0] 
	//		メモリをインクリメントします 
	//================================================
	private void __INC( ushort addr )
	{
		int value = Read08( addr );
		value += 1;
		Write08( addr , (byte)value );
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	INX	[N:0:0:0:0:0:Z:0] 
	//		Xをインクリメントします 
	//================================================
	private void __INX()
	{
		REG_X += 1;
		STA_N = REG_X;
		STA_Z = REG_X;
	}

	//================================================
	//	INY	[N:0:0:0:0:0:Z:0] 
	//		Yをインクリメントします 
	//================================================
	private void __INY()
	{
		REG_Y += 1;
		STA_N = REG_Y;
		STA_Z = REG_Y;
	}

	//================================================
	//	LSR	[N:0:0:0:0:0:Z:C] 
	//		Aを右へシフトします 
	//================================================
	private void __LSR()
	{
		STA_C = ( ( REG_A & 0x01 ) != 0 )? C_FLAG:0;
		REG_A >>= 1;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	LSR	[N:0:0:0:0:0:Z:C] 
	//		メモリを右へシフトします 
	//================================================
	private void __LSR( ushort addr )
	{
		int value = Read08( addr );
		STA_C = ( ( value & 0x01 ) != 0 )? C_FLAG:0;
		value >>= 1;
		Write08( addr , (byte)value );
		STA_N = value;
		STA_Z = value;
	}

	//================================================
	//	ORA	[N:0:0:0:0:0:Z:0] 
	//		Aとメモリを論理OR演算して結果をAへ返します 
	//================================================
	private void __ORA( ushort addr )
	{
		REG_A |= Read08( addr );
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ROL	[N:0:0:0:0:0:Z:C]
	//		Aを左へローテートします 
	//================================================
	private void __ROL()
	{
		byte old = REG_A;
		REG_A = (byte)( ( REG_A << 1 ) | ( ( STA_C == 0 )? 0x00:0x01 ) );
		STA_C = ( ( old & 0x80 ) != 0 )? C_FLAG:0;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ROL	[N:0:0:0:0:0:Z:C]
	//		メモリを左へローテートします 
	//================================================
	private void __ROL( ushort addr )
	{
		int value = Read08( addr );
		int old = value;
		value = (byte)( ( value << 1 ) | ( ( STA_C == 0 )? 0x00:0x01 ) );
		STA_C = ( ( old & 0x80 ) != 0 )? C_FLAG:0;
		STA_N = value;
		STA_Z = value;
		Write08( addr , (byte)value );
	}

	//================================================
	//	ROR	[N:0:0:0:0:0:Z:C]
	//		Aを右へローテートします 
	//================================================
	private void __ROR()
	{
		byte old = REG_A;
		REG_A = (byte)( ( REG_A >> 1 ) | ( ( STA_C == 0 )? 0x00:0x80 ) );
		STA_C = ( ( old & 0x01 ) != 0 )? C_FLAG:0;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	ROR	[N:0:0:0:0:0:Z:C]
	//		メモリを右へローテートします 
	//================================================
	private void __ROR( ushort addr )
	{
		int value = Read08( addr );
		int old = value;
		value = (byte)( ( value >> 1 ) | ( ( STA_C == 0 )? 0x00:0x80 ) );
		STA_C = ( ( old & 0x01 ) != 0 )? C_FLAG:0;
		STA_N = value;
		STA_Z = value;
		Write08( addr , (byte)value );
	}

	//================================================
	//	SBC	[N:V:0:0:0:0:Z:C]
	//		(A - メモリ - キャリーフラグの反転) を演算して結果をAへ返します 
	//================================================
	private void __SBC( ushort addr )
	{
		int data = Read08(addr);
		// 6502の減算: A - data - (1 - C) 
		int value = REG_A - data - (1 - STA_C);

		// Vフラグ: 加算と同様のロジック（データの補数との比較）
		STA_V = (((REG_A ^ value) & (REG_A ^ data) & 0x80) != 0) ? 1 : 0;

		// Cフラグ: 結果が0以上ならキャリーセット（ボロー（借用）がない状態）
		STA_C = (value >= 0) ? 1 : 0;

		REG_A = (byte)value;
		STA_N = REG_A;
		STA_Z = REG_A;
	}

	//================================================
	//	BRA	サブ関数 
	//================================================
	private void __BRANCH( bool flag )
	{
		// ブランチしない時 CYCLE2、ブランチするときCYCLE3 
		// アドレス計算時に上位バイトに繰り上がりが発生する場合CYCLE1 
		// 出典)http://wentwayup.tamaliver.jp/e166485.html 
		// 分岐先のアドレス bit15:8 が異なると 4 cycle かかります。
		// 出典)http://d.hatena.ne.jp/na6ko/20130629/p1 
		// ※恐らく演算後の上位バイトに変化があった場合のことかと思われ 
		if( flag )
		{
			// 分岐前のPC上位バイトを保持（ページ跨ぎ判定用）
			int oldPage = REG_PC & 0xFF00;

			// 現在のPCは「命令(1byte) + オペランド(1byte)」を読み終えた直後なので、
			// そこから相対アドレス(m_Imm1)分ジャンプする
			// sbyteにキャストすることで、0x80～0xFFが自動的に -128～-1 になる
			sbyte offset = (sbyte)m_Imm1;
			REG_PC = (ushort)( REG_PC + 2 + offset );

			AddCpuCycle( 3 );

			// ページ跨ぎ（上位バイトの変化）が発生した場合は +1 サイクル
			if( oldPage != ( REG_PC & 0xFF00 ) )
			{
				AddCpuCycle( 1 );
			}
		}
		else
		{
			// 分岐しない場合は、単純に次の命令へ（2バイト進む）
			REG_PC += 2;
			AddCpuCycle( 2 );
		}
	}

	//================================================
	//	NMI割り込み(V-BLANK) 
	//================================================
	public void __NMI()
	{
		PUSH_SP16( REG_PC );	// PC退避 
		STA_B = 0;
		PUSH_SP( STA_P );

		STA_I = I_FLAG;			// 割り込み禁止フラグON 

		REG_PC = Read16( NMI_VECTOR );
		AddCpuCycle( 6 );
	}

	//================================================
	//	IRQ割り込み 
	//================================================
	public void __IRQ()
	{
		if( STA_I != 0 )
			return;

		PUSH_SP16( REG_PC );	// PC退避 
		STA_B = 0;
		PUSH_SP( STA_P );

		STA_I = I_FLAG;			// 割り込み禁止フラグON 

		REG_PC = Read16( IRQ_VECTOR );
		AddCpuCycle( 6 );
	}



	public int	m_Frame = 0;
	public int m_Count = 0;
	public bool m_Loop = true;


	public bool Run()
	{
		m_VBlank = false;
		m_ScanLine = 0;
		CPU_CYCLE = 0;

		m_APU.ResetFrameSync(); // LastSyncCycle を 0 に戻す
		m_APU.m_LastSyncCycle = 0;
        m_APU.m_RegData[1].m_EventCycles = 0; // APU側の時計をリセット

		Write08( REG_PPUSTATUS , (byte)( Read08( REG_PPUSTATUS ) & ~( REG_PPUSTATUS_VBLANK ) ) );
		loopy_v = loopy_t;
		m_PPU.m_DrawLine = 0;
		m_PPU.m_Spr0HitEnd = false;

		// 全スキャンラインを回し切るまでループ ---
		while (m_ScanLine <= CRT_VBLANK_END)
		{
			// 1ライン分の実行境界
			int targetCycle = (int)( CPU_CYCLE_DEF * ( m_ScanLine + 1 ) );

			// 現在のラインの処理が終わるまで命令を実行
			while (CPU_CYCLE < targetCycle)
			{
				// IRQチェック
				if (m_IrqReq)
				{
					m_IrqReq = false;
					int oldSycleIrq = CPU_CYCLE;
					__IRQ();
					if (m_APU != null) m_APU.SyncAudio(CPU_CYCLE);
					m_NES.m_Mapper.Cycle(CPU_CYCLE - oldSycleIrq);
				}

				// 対象命令コードを取得 
				int oldSycleCmd = CPU_CYCLE;
				m_Imm0 = Read08( REG_PC );
				m_Imm1 = Read08( (ushort)( REG_PC + 1 ) );
				m_Imm2 = Read08( (ushort)( REG_PC + 2 ) );
/*
			{
				if( REG_PC >= 0x8014 )
				{
					NesMain.print( 
						"A:"+REG_A.ToString("X2")+
						", X:"+REG_X.ToString("X2")+
						", Y:"+REG_Y.ToString("X2")+
						", REG_S:"+REG_SP.ToString("X2")+
						" FLAG:$"+STA_P.ToString("X2")+
						":[		]   PC:$"+REG_PC.ToString("X4") );
				}
			}
*/

				// 命令実行 
				switch( m_Imm0 )
				{
					//================================================
					//	 0xA9 LDA	[N:0:0:0:0:0:Z:0] Immediate 2,2 
					//	 	メモリからAにロードします 
					//================================================
					case 0xA9:
					{
						__LDA( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xA5 LDA	[N:0:0:0:0:0:Z:0]	Zeropage 2,3 
					//================================================
					case 0xA5:
					{
						__LDA( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xB5 LDA	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,4 
					//================================================
					case 0xB5:
					{
						__LDA( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xAD LDA	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0xAD:
					{
						__LDA( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xBD LDA	[N:0:0:0:0:0:Z:0]	Absolute, X 3,4 
					//================================================
					case 0xBD:
					{
						__LDA( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xB9 LDA	[N:0:0:0:0:0:Z:0]	Absolute, Y 3,4 
					//================================================
					case 0xB9:
					{
						__LDA( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xA1 LDA	[N:0:0:0:0:0:Z:0]	(Indirect, X) 2,6 
					//================================================
					case 0xA1:
					{
						__LDA( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xB1 LDA	[N:0:0:0:0:0:Z:0]	(Indirect), Y 2,5 
					//================================================
					case 0xB1:
					{
						__LDA( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	 0xA2 LDX	[N:0:0:0:0:0:Z:0]	Immediate 2,2 
					//	 	メモリからXにロードします 
					//================================================
					case 0xA2:
					{
						__LDX( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xA6 LDX	[N:0:0:0:0:0:Z:0]	Zeropage 2,3 
					//================================================
					case 0xA6:
					{
						__LDX( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xB6 LDX	[N:0:0:0:0:0:Z:0]	Zeropage, Y 2,4 
					//================================================
					case 0xB6:
					{
						__LDX( GetZeropageY() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xAE LDX	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0xAE:
					{
						__LDX( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xBE LDX	[N:0:0:0:0:0:Z:0]	Absolute, Y 3,4 
					//================================================
					case 0xBE:
					{
						__LDX( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0xA0 LDY	[N:0:0:0:0:0:Z:0]	Immediate 2,2 
					//================================================
					case 0xA0:
					{
						__LDY( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xA4 LDY	[N:0:0:0:0:0:Z:0]	Zeropage 2,3 
					//================================================
					case 0xA4:
					{
						__LDY( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xB4 LDY	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,4 
					//================================================
					case 0xB4:
					{
						__LDY( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xAC LDY	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0xAC:
					{
						__LDY( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xBC LDY	[N:0:0:0:0:0:Z:0]	Absolute, X 3,4 
					//================================================
					case 0xBC:
					{
						__LDY( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0x85 STA	[0:0:0:0:0:0:0:0]	Zeropage 2,3 
					//	 	Aからメモリにストアします 
					//================================================
					case 0x85:
					{
						__STA( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x95 STA	[0:0:0:0:0:0:0:0]	Zeropage, X 2,4 
					//================================================
					case 0x95:
					{
						__STA( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x8D STA	[0:0:0:0:0:0:0:0]	Absolute 3,4 
					//================================================
					case 0x8D:
					{
						__STA( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x9D STA	[0:0:0:0:0:0:0:0]	Absolute, X 3,5 
					//================================================
					case 0x9D:
					{
						__STA( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x99 STA	[0:0:0:0:0:0:0:0]	Absolute, Y 3,5 
					//================================================
					case 0x99:
					{
						__STA( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x81 STA	[0:0:0:0:0:0:0:0]	(Indirect, X) 2,6 
					//================================================
					case 0x81:
					{
						__STA( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x91 STA	[0:0:0:0:0:0:0:0]	(Indirect), Y 2,6 
					//================================================
					case 0x91:
					{
						__STA( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;



					//================================================
					//	0x86 STX	[0:0:0:0:0:0:0:0]	Zeropage 2,3 
					//	 	Xからメモリにストアします 
					//================================================
					case 0x86:
					{
						__STX( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x96 STX	[0:0:0:0:0:0:0:0]	Zeropage, Y 2,4 
					//================================================
					case 0x96:
					{
						__STX( GetZeropageY() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x8E STX	[0:0:0:0:0:0:0:0]	Absolute 3,4 
					//================================================
					case 0x8E:
					{
						__STX( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0x84 STY	[0:0:0:0:0:0:0:0]	Zeropage 2,3 
					//	 	Yからメモリにストアします 
					//================================================
					case 0x84:
					{
						__STY( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x94 STY	[0:0:0:0:0:0:0:0]	Zeropage, X 2,4 
					//================================================
					case 0x94:
					{
						__STY( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x8C STY	[0:0:0:0:0:0:0:0]	Absolute 3,4 
					//================================================
					case 0x8C:
					{
						__STY( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0xAA TAX	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//	 	AをXへコピーします 
					//================================================
					case 0xAA:
					{
						__TAX();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0xA8 TAY	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//	 	AをYへコピーします 
					//================================================
					case 0xA8:
					{
						__TAY();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0xBA TSX	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//	 	SをXへコピーします 
					//================================================
					case 0xBA:
					{
						__TSX();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x8A TXA	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//	 	XをAへコピーします 
					//================================================
					case 0x8A:
					{
						__TXA();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x9A TXS	[0:0:0:0:0:0:0:0]	Implied 1,2 
					//	 	XをSへコピーします 
					//================================================
					case 0x9A:
					{
						__TXS();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x98 TYA	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//	 	YをAへコピーします 
					//================================================
					case 0x98:
					{
						__TYA();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x69 ADC	[N:V:0:0:0:0:Z:C]	Immediate 2,2 
					//		(A + メモリ + キャリーフラグ) を演算して結果をAへ返します。 
					//================================================
					case 0x69:
					{
						__ADC( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x65 ADC	[N:V:0:0:0:0:Z:C]	Zeropage 2,3 
					//================================================
					case 0x65:
					{
						__ADC( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x75 ADC	[N:V:0:0:0:0:Z:C]	Zeropage, X 2,4 
					//================================================
					case 0x75:
					{
						__ADC( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x6D ADC	[N:V:0:0:0:0:Z:C]	Absolute 3,4 
					//================================================
					case 0x6D:
					{
						__ADC( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x7D ADC	[N:V:0:0:0:0:Z:C]	Absolute, X 3,4 
					//================================================
					case 0x7D:
					{
						__ADC( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x79 ADC	[N:V:0:0:0:0:Z:C]	Absolute, Y 3,4 
					//================================================
					case 0x79:
					{
						__ADC( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x61 ADC	[N:V:0:0:0:0:Z:C]	(Indirect, X) 2,6 
					//================================================
					case 0x61:
					{
						__ADC( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x71 ADC	[N:V:0:0:0:0:Z:C]	(Indirect), Y 2,5 
					//================================================
					case 0x71:
					{
						__ADC( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0x29 AND	[N:0:0:0:0:0:Z:0]	Immediate 2,2 
					//		Aとメモリを論理AND演算して結果をAへ返します 
					//================================================
					case 0x29:
					{
						__AND( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x25 AND	[N:0:0:0:0:0:Z:0]	Zeropage  2,3 
					//================================================
					case 0x25:
					{
						__AND( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x35 AND	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,4 
					//================================================
					case 0x35:
					{
						__AND( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x2D AND	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0x2D:
					{
						__AND( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x3D AND	[N:0:0:0:0:0:Z:0]	Absolute, X 3,4 
					//================================================
					case 0x3D:
					{
						__AND( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x39 AND	[N:0:0:0:0:0:Z:0]	Absolute, Y 3,4 
					//================================================
					case 0x39:
					{
						__AND( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x21 AND	[N:0:0:0:0:0:Z:0]	(Indirect, X) 2,6 
					//================================================
					case 0x21:
					{
						__AND( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x31 AND	[N:0:0:0:0:0:Z:0]	(Indirect), Y 2,5 
					//================================================
					case 0x31:
					{
						__AND( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0x0A ASL	[N:0:0:0:0:0:Z:C]	Immediate 1,2 
					//		Aを左へシフトします。
					//================================================
					case 0x0A:
					{
						__ASL();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x06 ASL	[N:0:0:0:0:0:Z:C]	Zeropage 2,5 
					//================================================
					case 0x06:
					{
						__ASL( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x16 ASL	[N:0:0:0:0:0:Z:C]	Zeropage, X 2,6 
					//================================================
					case 0x16:
					{
						__ASL( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x0E ASL	[N:0:0:0:0:0:Z:C]	Absolute 3,6 
					//================================================
					case 0x0E:
					{
						__ASL( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x1E ASL	[N:0:0:0:0:0:Z:C]	Absolute, X 3,7 
					//================================================
					case 0x1E:
					{
						__ASL( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0x24 BIT	[N:V:0:0:0:0:Z:0]	Zeropage 2,3 
					//		Aとメモリをビット比較演算します 
					//================================================
					case 0x24:
					{
						__BIT( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x2C BIT	[N:V:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0x2C:
					{
						__BIT( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;




					//================================================
					//	0xC9 CMP	[N:0:0:0:0:0:Z:C]	Immediate 2,2 
					//		Aとメモリを比較演算します 
					//================================================
					case 0xC9:
					{
						__CMP( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xC5 CMP	[N:0:0:0:0:0:Z:C]	Zeropage 2,3 
					//================================================
					case 0xC5:
					{
						__CMP( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xD5 CMP	[N:0:0:0:0:0:Z:C]	Zeropage, X 2,4 
					//================================================
					case 0xD5:
					{
						__CMP( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xCD CMP	[N:0:0:0:0:0:Z:C]	Absolute 3,4 
					//================================================
					case 0xCD:
					{
						__CMP( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xDD CMP	[N:0:0:0:0:0:Z:C]	Absolute, X 3,4 
					//================================================
					case 0xDD:
					{
						__CMP( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xD9 CMP	[N:0:0:0:0:0:Z:C]	Absolute, Y 3,4 
					//================================================
					case 0xD9:
					{
						__CMP( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xC1 CMP	[N:0:0:0:0:0:Z:C]	(Indirect, X) 2,6 
					//================================================
					case 0xC1:
					{
						__CMP( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xD1 CMP	[N:0:0:0:0:0:Z:C]	(Indirect), Y 2,5 
					//================================================
					case 0xD1:
					{
						__CMP( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0xE0 CPX	[N:0:0:0:0:0:Z:C]	Immediate 2,2 
					//		Xとメモリを比較演算します 
					//================================================
					case 0xE0:
					{
						__CPX( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xE4 CPX	[N:0:0:0:0:0:Z:C]	Zeropage 2,3 
					//================================================
					case 0xE4:
					{
						__CPX( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xEC CPX	[N:0:0:0:0:0:Z:C]	Absolute 3,4 
					//================================================
					case 0xEC:
					{
						__CPX( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0xC0 CPY	[N:0:0:0:0:0:Z:C]	Immediate 2,2 
					//		Yとメモリを比較演算します 
					//================================================
					case 0xC0:
					{
						__CPY( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xC4 CPY	[N:0:0:0:0:0:Z:C]	Zeropage 2,3 
					//================================================
					case 0xC4:
					{
						__CPY( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xCC CPY	[N:0:0:0:0:0:Z:C]	Absolute 3,4 
					//================================================
					case 0xCC:
					{
						__CPY( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0xC6 DEC	[N:0:0:0:0:0:Z:0]	Zeropage 2,5 
					//		メモリをデクリメントします。 
					//================================================
					case 0xC6:
					{
						__DEC( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0xD6 DEC	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,6 
					//================================================
					case 0xD6:
					{
						__DEC( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xCE DEC	[N:0:0:0:0:0:Z:0]	Absolute 3,6 
					//================================================
					case 0xCE:
					{
						__DEC( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xDE DEC	[N:0:0:0:0:0:Z:0]	Absolute, X 3,7 
					//================================================
					case 0xDE:
					{
						__DEC( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0xCA DEX	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//		Xをデクリメントします 
					//================================================
					case 0xCA:
					{
						__DEX();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x88 DEY	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//		Yをデクリメントします 
					//================================================
					case 0x88:
					{
						__DEY();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x49 EOR	[N:0:0:0:0:0:Z:0]	Immediate 2,2 
					//		Aとメモリを論理XOR演算して結果をAへ返します 
					//================================================
					case 0x49:
					{
						__EOR( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x45 EOR	[N:0:0:0:0:0:Z:0]	Zeropage 2,3 
					//================================================
					case 0x45:
					{
						__EOR( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x55 EOR	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,4 
					//================================================
					case 0x55:
					{
						__EOR( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x4D EOR	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0x4D:
					{
						__EOR( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x5D EOR	[N:0:0:0:0:0:Z:0]	Absolute, X 3,4 
					//================================================
					case 0x5D:
					{
						__EOR( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x59 EOR	[N:0:0:0:0:0:Z:0]	Absolute, Y 3,4 
					//================================================
					case 0x59:
					{
						__EOR( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x41 EOR	[N:0:0:0:0:0:Z:0]	(Indirect, X) 2,6 
					//================================================
					case 0x41:
					{
						__EOR( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x51 EOR	[N:0:0:0:0:0:Z:0]	(Indirect), Y 2,5 
					//================================================
					case 0x51:
					{
						__EOR( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0xE6 INC	[N:0:0:0:0:0:Z:0]	Zeropage 2,5 
					//		メモリをインクリメントします 
					//================================================
					case 0xE6:
					{
						__INC( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0xF6 INC	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,6 
					//================================================
					case 0xF6:
					{
						__INC( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xEE INC	[N:0:0:0:0:0:Z:0]	Absolute 3,6 
					//================================================
					case 0xEE:
					{
						__INC( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xFE INC	[N:0:0:0:0:0:Z:0]	Absolute, X 3,7 
					//================================================
					case 0xFE:
					{
						__INC( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0xE8 INX	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//		Xをインクリメントします 
					//================================================
					case 0xE8:
					{
						__INX();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0xC8 INY	[N:0:0:0:0:0:Z:0]	Implied 1,2 
					//		Yをインクリメントします 
					//================================================
					case 0xC8:
					{
						__INY();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x4A LSR	[N:0:0:0:0:0:Z:C]	Accumulator 1,2 
					//		Aを右へシフトします 
					//================================================
					case 0x4A:
					{
						__LSR();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x46 LSR	[N:0:0:0:0:0:Z:C]	Zeropage 2,5 
					//================================================
					case 0x46:
					{
						__LSR( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x56 LSR	[N:0:0:0:0:0:Z:C]	Zeropage, X 
					//================================================
					case 0x56:
					{
						__LSR( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x4E LSR	[N:0:0:0:0:0:Z:C]	Absolute 3,6 
					//================================================
					case 0x4E:
					{
						__LSR( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x5E LSR	[N:0:0:0:0:0:Z:C]	Absolute, X 3,7 
					//================================================
					case 0x5E:
					{
						__LSR( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0x09 ORA	[N:0:0:0:0:0:Z:0]	Immediate 2,2 
					//		Aとメモリを論理OR演算して結果をAへ返します。 
					//================================================
					case 0x09:
					{
						__ORA( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x05 ORA	[N:0:0:0:0:0:Z:0]	Zeropage 2,3 
					//================================================
					case 0x05:
					{
						__ORA( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x15 ORA	[N:0:0:0:0:0:Z:0]	Zeropage, X 2,4 
					//================================================
					case 0x15:
					{
						__ORA( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x0D ORA	[N:0:0:0:0:0:Z:0]	Absolute 3,4 
					//================================================
					case 0x0D:
					{
						__ORA( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x1D ORA	[N:0:0:0:0:0:Z:0]	Absolute, X 3,4 
					//================================================
					case 0x1D:
					{
						__ORA( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x19 ORA	[N:0:0:0:0:0:Z:0]	Absolute, Y 3,4 
					//================================================
					case 0x19:
					{
						__ORA( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0x01 ORA	[N:0:0:0:0:0:Z:0]	(Indirect, X) 2,6 
					//================================================
					case 0x01:
					{
						__ORA( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x11 ORA	[N:0:0:0:0:0:Z:0]	(Indirect), Y 2,5 
					//================================================
					case 0x11:
					{
						__ORA( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0x2A ROL	[N:0:0:0:0:0:Z:C]	Accumulator 1,2 
					//		Aを左へローテートします 
					//================================================
					case 0x2A:
					{
						__ROL();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x26 ROL	[N:0:0:0:0:0:Z:C]	Zeropage 2,5 
					//		Zeropageメモリを左へローテートします。 
					//================================================
					case 0x26:
					{
						__ROL( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x36 ROL	[N:0:0:0:0:0:Z:C]	Zeropage, X 2,6 
					//		メモリを左へローテートします 
					//================================================
					case 0x36:
					{
						__ROL( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x2E ROL	[N:0:0:0:0:0:Z:C]	Absolute 3,6 
					//		メモリを左へローテートします 
					//================================================
					case 0x2E:
					{
						__ROL( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x3E ROL	[N:0:0:0:0:0:Z:C]	Absolute, X 3,7 
					//		メモリを左へローテートします。
					//================================================
					case 0x3E:
					{
						__ROL( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0x6A ROR	[N:0:0:0:0:0:Z:C]	Immediate 1,2 
					//		Aを右へローテートします 
					//================================================
					case 0x6A:
					{
						__ROR();
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x66 ROR	[N:0:0:0:0:0:Z:C]	Zeropage 2,5 
					//================================================
					case 0x66:
					{
						__ROR( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x76 ROR	[N:0:0:0:0:0:Z:C]	Zeropage, X 2,6 
					//================================================
					case 0x76:
					{
						__ROR( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x6E ROR	[N:0:0:0:0:0:Z:C]	Absolute 3,6 
					//================================================
					case 0x6E:
					{
						__ROR( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x7E ROR	[N:0:0:0:0:0:Z:C]	Absolute, X 3,7 
					//================================================
					case 0x7E:
					{
						__ROR( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0xE9 SBC	[N:V:0:0:0:0:Z:C]	Immediate 2,2 
					//		(A - メモリ - キャリーフラグの反転) を演算して結果をAへ返します 
					//================================================
					case 0xE9:
					{
						__SBC( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					case 0xEB:
					{
						__SBC( GetImmediate() );
						REG_PC += 2;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xE5 SBC	[N:V:0:0:0:0:Z:C]	Zeropage 2,3 
					//================================================
					case 0xE5:
					{
						__SBC( GetZeropage() );
						REG_PC += 2;
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0xF5 SBC	[N:V:0:0:0:0:Z:C]	Zeropage, X 2,4 
					//================================================
					case 0xF5:
					{
						__SBC( GetZeropageX() );
						REG_PC += 2;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xED SBC	[N:V:0:0:0:0:Z:C]	Absolute 3,4 
					//================================================
					case 0xED:
					{
						__SBC( GetAbs() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xFD SBC	[N:V:0:0:0:0:Z:C]	Absolute, X 3,4 
					//================================================
					case 0xFD:
					{
						__SBC( GetAbsX() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xF9 SBC	[N:V:0:0:0:0:Z:C]	Absolute, Y 3,4 
					//================================================
					case 0xF9:
					{
						__SBC( GetAbsY() );
						REG_PC += 3;
						AddCpuCycle( 4 );
					}
					break;

					//================================================
					//	0xE1 SBC	[N:V:0:0:0:0:Z:C]	(Indirect, X) 2,6 
					//================================================
					case 0xE1:
					{
						__SBC( GetIndexIndirectX() );
						REG_PC += 2;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0xF1 SBC	[N:V:0:0:0:0:Z:C]	(Indirect), Y 2,5 
					//================================================
					case 0xF1:
					{
						__SBC( GetIndirectIndexY() );
						REG_PC += 2;
						AddCpuCycle( 5 );
					}
					break;



					//================================================
					//	0x48 PHA	[0:0:0:0:0:0:0:0]	Implied 1,3 
					//		Aをスタックにプッシュします 
					//================================================
					case 0x48:
					{
						PUSH_SP( REG_A );
						REG_PC += 1;
						AddCpuCycle( 3 );
					}
					break;



					//================================================
					//	0x08 PHP	[0:0:0:0:0:0:0:0]	Implied 1,3 
					//		Pをスタックにプッシュします 
					//================================================
					case 0x08:
					{
						STA_B = B_FLAG;		// http://pgate1.at-ninja.jp/NES_on_FPGA/nes_cpu.htm (PHP)によってスタックに格納する状態フラグでは、ブレイクフラグをセットしています。 
	//					STA_R = R_FLAG;
						PUSH_SP( STA_P );
						REG_PC += 1;
						AddCpuCycle( 3 );
					}
					break;



					//================================================
					//	0x68 PLA	[N:0:0:0:0:0:Z:0]	Implied 1,4 
					//		スタックからAにポップします 
					//================================================
					case 0x68:
					{
						REG_A = POP_SP();
						STA_N = REG_A;
						STA_Z = REG_A;
						REG_PC += 1;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0x28 PLP	[N:V:R:B:D:I:Z:C]	Implied 1,4 
					//		スタックからPにポップします 
					//================================================
					case 0x28:
					{
						STA_P = POP_SP();
						REG_PC += 1;
						AddCpuCycle( 4 );
					}
					break;



					//================================================
					//	0x4C JMP	[0:0:0:0:0:0:0:0]	Absolute 3,3 
					//		アドレスへジャンプします 
					//================================================
					case 0x4C:
					{
						REG_PC += 1;
						REG_PC = GetAbs();
						AddCpuCycle( 3 );
					}
					break;

					//================================================
					//	0x6C JMP	[0:0:0:0:0:0:0:0]	Indirect 3,5 
					//		アドレスへジャンプします。 
					//================================================
					case 0x6C:
					{
						ushort addr = GetAbs(); // オペランドから参照先アドレス(例:$01FF)を取得

						// 下位バイトの取得
						byte low = Read08(addr);

						// 上位バイトの取得（実機バグ：ページを跨がず、同じページ内の先頭に戻る）
						// 例：addrが$01FFなら、次は$0200ではなく$0100を読む
						ushort nextAddr = (ushort)((addr & 0xFF00) | ((addr + 1) & 0x00FF));
						byte high = Read08(nextAddr);

						REG_PC = (ushort)(low | (high << 8));

						AddCpuCycle( 5 );
					}
					break;

					//================================================
					//	0x20 JSR	[0:0:0:0:0:0:0:0]	Absolute 3,6 
					//		サブルーチンを呼び出します 
					// ちなみに 6502 にはバグがあって、JSR 命令でスタックに格納される復帰先アドレスの値は
					// 「実際の値マイナス１」の値が格納されて、RTS 時に（自動的に）復帰先アドレスをプラス１することで整合性を保っている。
					// 出典)http://d.hatena.ne.jp/EXCEED/20091029
					//================================================
					case 0x20:
					{
						REG_PC += 1;
						PUSH_SP16( (ushort)( REG_PC + 1 ) );
						REG_PC = GetAbs();
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x60 RTS	[0:0:0:0:0:0:0:0]	Implied 1,6 
					//		サブルーチンから復帰します 
					//================================================
					case 0x60:
					{
						REG_PC = POP_SP16();
						REG_PC += 1;
						AddCpuCycle( 6 );
					}
					break;

					//================================================
					//	0x40 RTI	[N:V:R:B:D:I:Z:C]	Implied 1,6 
					//		割り込みルーチンから復帰します 
					//================================================
					case 0x40:
					{
						STA_P = POP_SP();
						REG_PC = POP_SP16();
						AddCpuCycle( 6 );
					}
					break;



					//================================================
					//	0x90 BCC	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		キャリーフラグがクリアされている時にブランチします 
					//================================================
					case 0x90:
					{
						__BRANCH( STA_C == 0 );
					}
					break;

					//================================================
					//	0xB0 BCS	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		キャリーフラグがセットされている時にブランチします 
					//================================================
					case 0xB0:
					{
						__BRANCH( STA_C != 0 );
					}
					break;

					//================================================
					//	0xF0 BEQ	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		ゼロフラグがセットされている時にブランチします 
					//================================================
					case 0xF0:
					{
						__BRANCH( STA_Z != 0 );
					}
					break;

					//================================================
					//	0x30 BMI	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		ネガティブフラグがセットされている時にブランチします 
					//================================================
					case 0x30:
					{
						__BRANCH( STA_N != 0 );
					}
					break;

					//================================================
					//	0xD0 BNE	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		ゼロフラグがクリアされている時にブランチします 
					//================================================
					case 0xD0:
					{
						__BRANCH( STA_Z == 0 );
					}
					break;

					//================================================
					//	0x10 BPL	[0:0:0:0:0:0:0:0]	Relative 
					//		ネガティブフラグがクリアされている時にブランチします 
					//================================================
					case 0x10:
					{
						__BRANCH( STA_N == 0 );
					}
					break;

					//================================================
					//	0x50 BVC	[0:0:0:0:0:0:0:0]	Relative 2,2 
					//		オーバーフローフラグがクリアされている時にブランチします 
					//================================================
					case 0x50:
					{
						__BRANCH( STA_V == 0 );
					}
					break;

					//================================================
					//	0x70 BVS	[0:0:0:0:0:0:0:0]	Relative 
					//		オーバーフローフラグがセットされている時にブランチします 
					//================================================
					case 0x70:
					{
						__BRANCH( STA_V != 0 );
					}
					break;



					//================================================
					//	0x18 CLC	[0:0:0:0:0:0:0:C]	Implied 1,2 
					//		キャリーフラグをクリアします。 
					//================================================
					case 0x18:
					{
						STA_C = 0;
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xD8 CLD	[N:0:0:0:0:0:Z:C]	Zeropage, X 1,2 
					//		BCDモードから通常モードに戻ります。ファミコンでは実装されていません。
					//================================================
					case 0xD8:
					{
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x58 CLI	[0:0:0:0:0:I:0:0]	Implied 1,2 
					//		IRQ割り込みを許可します。 
					//================================================
					case 0x58:
					{
						STA_I = 0;
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xB8 CLV	[0:V:0:0:0:0:0:0]	Implied 
					//		オーバーフローフラグをクリアします。 
					//================================================
					case 0xB8:
					{
						STA_V = 0;
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x38 SEC	[0:0:0:0:0:0:0:C]	Implied 1,2 
					//		キャリーフラグをセットします。 
					//================================================
					case 0x38:
					{
						STA_C = C_FLAG;
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0xF8 SED	[0:0:0:0:0:0:0:0]	Implied 1,2 
					//	BCDモードに設定します。ファミコンでは実装されていません。 
					//================================================
					case 0xF8:
					{
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;

					//================================================
					//	0x78 SEI	[0:0:0:0:0:I:0:0]	Implied 1,2 
					//		IRQ割り込みを禁止します。 
					//================================================
					case 0x78:
					{
						STA_I = I_FLAG;
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0x00 BRK	[0:0:0:B:0:0:0:0]	Implied 1,7 
					//		ソフトウェア割り込みを起こします。 
					//	note:
					//		BRK命令を実行した場合、$FFFE および $FFFF の２バイトの値をＰＣにロードする 
					//		割り込みが禁止状態(I フラグのビットが１)であってもBRK命令は実行される 
					//		ステータスレジスタＰをスタックへ退避する 
					//		テータスレジスタＰをスタックへ退避する際のブレークコマンド(B フラグ)のビットが１にセットされる 
					//		スタックに退避されるＰＣの値が BRK+2 になる 
					//		出典)http://www.geocities.jp/team_zero_three/6502/
					//================================================
					case 0x00:
					{
						PUSH_SP16( (ushort)( REG_PC + 2 ) );
						STA_B = B_FLAG;
						PUSH_SP( STA_P );

						STA_I = I_FLAG;			// 割り込み禁止フラグON 

						REG_PC = Read16( IRQ_VECTOR );
						AddCpuCycle( 7 );
					}
					break;



					//================================================
					//	0xEA NOP	[0:0:0:0:0:0:0:0]	Implied 1,2 
					//		空の命令を実行します。 
					//================================================
					case 0xEA:
					{
						REG_PC += 1;
						AddCpuCycle( 2 );
					}
					break;



					//================================================
					//	0xXX 未定義	[0:0:0:0:0:0:0:0] 
					//================================================
	/*
					case 0x02: _CmdUndefined(); break;
					case 0x03: _CmdUndefined(); break;
					case 0x04: _CmdUndefined(); break;
					case 0x07: _CmdUndefined(); break;
					case 0x0B: _CmdUndefined(); break;
					case 0x0C: _CmdUndefined(); break;
					case 0x0F: _CmdUndefined(); break;
					case 0x12: _CmdUndefined(); break;
					case 0x13: _CmdUndefined(); break;
					case 0x14: _CmdUndefined(); break;
					case 0x17: _CmdUndefined(); break;
					case 0x1A: _CmdUndefined(); break;
					case 0x1B: _CmdUndefined(); break;
					case 0x1C: _CmdUndefined(); break;
					case 0x1F: _CmdUndefined(); break;
					case 0x22: _CmdUndefined(); break;
					case 0x23: _CmdUndefined(); break;
					case 0x27: _CmdUndefined(); break;
					case 0x2B: _CmdUndefined(); break;
					case 0x2F: _CmdUndefined(); break;
					case 0x32: _CmdUndefined(); break;
					case 0x33: _CmdUndefined(); break;
					case 0x34: _CmdUndefined(); break;
					case 0x37: _CmdUndefined(); break;
					case 0x3A: _CmdUndefined(); break;
					case 0x3B: _CmdUndefined(); break;
					case 0x3C: _CmdUndefined(); break;
					case 0x3F: _CmdUndefined(); break;
					case 0x42: _CmdUndefined(); break;
					case 0x43: _CmdUndefined(); break;
					case 0x44: _CmdUndefined(); break;
					case 0x47: _CmdUndefined(); break;
					case 0x4B: _CmdUndefined(); break;
					case 0x4F: _CmdUndefined(); break;
					case 0x52: _CmdUndefined(); break;
					case 0x53: _CmdUndefined(); break;
					case 0x54: _CmdUndefined(); break;
					case 0x57: _CmdUndefined(); break;
					case 0x5A: _CmdUndefined(); break;
					case 0x5B: _CmdUndefined(); break;
					case 0x5C: _CmdUndefined(); break;
					case 0x5F: _CmdUndefined(); break;
					case 0x62: _CmdUndefined(); break;
					case 0x63: _CmdUndefined(); break;
					case 0x64: _CmdUndefined(); break;
					case 0x67: _CmdUndefined(); break;
					case 0x6B: _CmdUndefined(); break;
					case 0x6F: _CmdUndefined(); break;
					case 0x72: _CmdUndefined(); break;
					case 0x73: _CmdUndefined(); break;
					case 0x74: _CmdUndefined(); break;
					case 0x77: _CmdUndefined(); break;
					case 0x7A: _CmdUndefined(); break;
					case 0x7B: _CmdUndefined(); break;
					case 0x7C: _CmdUndefined(); break;
					case 0x7F: _CmdUndefined(); break;
					case 0x80: _CmdUndefined(); break;
					case 0x82: _CmdUndefined(); break;
					case 0x83: _CmdUndefined(); break;
					case 0x87: _CmdUndefined(); break;
					case 0x89: _CmdUndefined(); break;
					case 0x8B: _CmdUndefined(); break;
					case 0x8F: _CmdUndefined(); break;
					case 0x92: _CmdUndefined(); break;
					case 0x93: _CmdUndefined(); break;
					case 0x97: _CmdUndefined(); break;
					case 0x9B: _CmdUndefined(); break;
					case 0x9C: _CmdUndefined(); break;
					case 0x9E: _CmdUndefined(); break;
					case 0x9F: _CmdUndefined(); break;
					case 0xA3: _CmdUndefined(); break;
					case 0xA7: _CmdUndefined(); break;
					case 0xAB: _CmdUndefined(); break;
					case 0xAF: _CmdUndefined(); break;
					case 0xB2: _CmdUndefined(); break;
					case 0xB3: _CmdUndefined(); break;
					case 0xB7: _CmdUndefined(); break;
					case 0xBB: _CmdUndefined(); break;
					case 0xBF: _CmdUndefined(); break;
					case 0xC2: _CmdUndefined(); break;
					case 0xC3: _CmdUndefined(); break;
					case 0xC7: _CmdUndefined(); break;
					case 0xCB: _CmdUndefined(); break;
					case 0xCF: _CmdUndefined(); break;
					case 0xD2: _CmdUndefined(); break;
					case 0xD3: _CmdUndefined(); break;
					case 0xD4: _CmdUndefined(); break;
					case 0xD7: _CmdUndefined(); break;
					case 0xDA: _CmdUndefined(); break;
					case 0xDB: _CmdUndefined(); break;
					case 0xDC: _CmdUndefined(); break;
					case 0xDF: _CmdUndefined(); break;
					case 0xE2: _CmdUndefined(); break;
					case 0xE3: _CmdUndefined(); break;
					case 0xE7: _CmdUndefined(); break;
					case 0xEB: _CmdUndefined(); break;
					case 0xEF: _CmdUndefined(); break;
					case 0xF2: _CmdUndefined(); break;
					case 0xF3: _CmdUndefined(); break;
					case 0xF4: _CmdUndefined(); break;
					case 0xF7: _CmdUndefined(); break;
					case 0xFA: _CmdUndefined(); break;
					case 0xFB: _CmdUndefined(); break;
					case 0xFC: _CmdUndefined(); break;
					case 0xFF: _CmdUndefined(); break;
	*/
					default: 
						_CmdUndefined();
						m_NES.m_ErrorResult.ErrorType = -2;
						m_NES.m_ErrorResult.ErrorCode = m_Imm0;
					break;
				}

				if( ( CPU_CYCLE - m_APU.m_LastSyncCycle) >= 128 )
					m_APU.SyncAudio( CPU_CYCLE );
				m_NES.m_Mapper.Cycle( CPU_CYCLE - oldSycleCmd );

				// 未定義命令などでエラーが出たら即座に抜ける
				if( m_Error != 0 )return true;

				// 無限ループガード（サイクルが進まない命令対策）
                if( CPU_CYCLE <= oldSycleCmd )CPU_CYCLE++;

			}

			// (targetCycle を超えた瞬間にここに来る
			m_PPU.PPU_MakeLineBuff();
			m_NES.m_Mapper.HSync(m_ScanLine);

			// VBlank開始判定
			if (m_ScanLine == CRT_VBLANK_START)
			{
				m_VBlank = true;

				// PPUSTATUSのVBlankフラグを立てる
				byte status = Read08(REG_PPUSTATUS);
				Write08(REG_PPUSTATUS, (byte)(Read08(REG_PPUSTATUS) | REG_PPUSTATUS_VBLANK));

				if( ( Read08( REG_PPUCTRL1 ) & REG_PPUCTRL1_VBRANK ) != 0 )
				{
					int oldSycleNmi = CPU_CYCLE;
					__NMI();
					if (m_APU != null) m_APU.SyncAudio( CPU_CYCLE );
					m_NES.m_Mapper.Cycle( CPU_CYCLE - oldSycleNmi );
				}
			}

			m_ScanLine++; // 次のラインへ
		}

		// フレーム終了処理 ---
		m_Frame++;
		m_APU.SyncAudio( CPU_CYCLE ); // 最後の余りを同期

		// マッパー側の「未処理イベント」を強制適用する
	    m_NES.m_Mapper.VSyncEnd(CPU_CYCLE);

    	m_APU.m_RegData[ 1 ].m_EventCycles = 0;
		m_NES.m_Mapper.VSyncEnd( CPU_CYCLE );

		return( m_Error == 0 ) ? false : true;
	}



	public void _CmdUndefined()
	{
		Debug.Log( "未定義命令: PC:" + "0x" + REG_PC.ToString( "X4" ) +  " , 0x" + m_Imm0.ToString( "X2" ));
		/*
				for( int cnt=m_History.Count-1 ; cnt>=0 ; cnt-- )
					Debug.Log( "\t" + m_History[ cnt ].addr.ToString( "X4" ) + "\t" + MnemonicList[m_History[ cnt ].value ] + "\t" + m_History[ cnt ].value + "\t" +  m_History[ cnt ].flag );
		*/
		//Application.Quit();
		REG_PC += 1;
		m_Error = 1;
		m_Loop = false;
	}

	// ここはどっかのサイトからコピペ 
	static public string[] MnemonicList =
	{
		// 0x00   0x01   0x02   0x03   0x04   0x05   0x06   0x07
		   "BRK", "ORA", "",	"",	"",	"ORA", "ASL", "",
		// 0x08   0x09   0x0A   0x0B   0x0C   0x0D   0x0E   0x0F
		   "PHP", "ORA", "ASL", "",	"",	"ORA", "ASL", "",
		
		// 0x10   0x11   0x12   0x13   0x14   0x15   0x16   0x17
		   "BPL", "ORA", "",	"",	"",	"ORA", "ASL", "",
		// 0x18   0x19   0x1A   0x1B   0x1C   0x1D   0x1E   0x1F
		   "CLC", "ORA", "",	"",	"",	"ORA", "ASL", "",
		
		// 0x20   0x21   0x22   0x23   0x24   0x25   0x26   0x27
		   "JSR", "AND", "",	"",	"BIT", "AND", "ROL", "",
		// 0x28   0x29   0x2A   0x2B   0x2C   0x2D   0x2E   0x2F
		   "PLP", "AND", "ROL", "",	"BIT", "AND", "ROL", "",
		
		// 0x30   0x31   0x32   0x33   0x34   0x35   0x36   0x37
		   "BMI", "AND", "",	"",	"",	"AND", "ROL", "",
		// 0x38   0x39   0x3A   0x3B   0x3C   0x3D   0x3E   0x3F
		   "SEC", "AND", "",	"",	"",	"AND", "ROL", "",
		
		// 0x40   0x41   0x42   0x43   0x44   0x45   0x46   0x47
		   "RTI", "EOR", "",	"",	"",	"EOR", "LSR", "",
		// 0x48   0x49   0x4A   0x4B   0x4C   0x4D   0x4E   0x4F
		   "PHA", "EOR", "LSR", "",	"JMP", "EOR", "LSR", "",
		
		// 0x50   0x51   0x52   0x53   0x54   0x55   0x56   0x57
		   "BVC", "EOR", "",	"",	"",	"EOR", "LSR", "",
		// 0x58   0x59   0x5A   0x5B   0x5C   0x5D   0x5E   0x5F
		   "CLI", "EOR", "",	"",	"",	"EOR", "LSR", "",
		
		// 0x60   0x61   0x62   0x63   0x64   0x65   0x66   0x67
		   "RTS", "ADC", "",	"",	"",	"ADC", "ROR", "",
		// 0x68   0x69   0x6A   0x6B   0x6C   0x6D   0x6E   0x6F
		   "PLA", "ADC", "ROR", "",	"JMP", "ADC", "ROR", "",
		
		// 0x70   0x71   0x72   0x73   0x74   0x75   0x76   0x77
		   "BVS", "ADC", "",	"",	"",	"ADC", "ROR", "",
		// 0x78   0x79   0x7A   0x7B   0x7C   0x7D   0x7E   0x7F
		   "SEI", "ADC", "",	"",	"",	"ADC", "ROR", "",
		
		// 0x80   0x81   0x82   0x83   0x84   0x85   0x86   0x87
		   "",	"STA", "",	"",	"STY", "STA", "STX", "",
		// 0x88   0x89   0x8A   0x8B   0x8C   0x8D   0x8E   0x8F
		   "DEY", "",	"TXA", "",	"STY", "STA", "STX", "",
		
		// 0x90   0x91   0x92   0x93   0x94   0x95   0x96   0x97
		   "BCC", "STA", "",	"",	"STY", "STA", "STX", "",
		// 0x98   0x99   0x9A   0x9B   0x9C   0x9D   0x9E   0x9F
		   "TYA", "STA", "TXS", "",	"",	"STA", "",	"",
		
		// 0xA0   0xA1   0xA2   0xA3   0xA4   0xA5   0xA6   0xA7
		   "LDY", "LDA", "LDX", "",	"LDY", "LDA", "LDX", "",
		// 0xA8   0xA9   0xAA   0xAB   0xAC   0xAD   0xAE   0xAF
		   "TAY", "LDA", "TAX", "",	"LDY", "LDA", "LDX", "",
		
		// 0xB0   0xB1   0xB2   0xB3   0xB4   0xB5   0xB6   0xB7
		   "BCS", "LDA", "",	"",	"LDY", "LDA", "LDX", "",
		// 0xB8   0xB9   0xBA   0xBB   0xBC   0xBD   0xBE   0xBF
		   "CLV", "LDA", "TSX", "",	"LDY", "LDA", "LDX", "",
		
		// 0xC0   0xC1   0xC2   0xC3   0xC4   0xC5   0xC6   0xC7
		   "CPY", "CMP", "",	"",	"CPY", "CMP", "DEC", "",
		// 0xC8   0xC9   0xCA   0xCB   0xCC   0xCD   0xCE   0xCF
		   "INY", "CMP", "DEX", "",	"CPY", "CMP", "DEC", "",
		
		// 0xD0   0xD1   0xD2   0xD3   0xD4   0xD5   0xD6   0xD7
		   "BNE", "CMP", "",	"",	"",	"CMP", "DEC", "",
		// 0xD8   0xD9   0xDA   0xDB   0xDC   0xDD   0xDE   0xDF
		   "CLD", "CMP", "",	"",	"",	"CMP", "DEC", "",
		
		// 0xE0   0xE1   0xE2   0xE3   0xE4   0xE5   0xE6   0xE7
		   "CPX", "SBC", "",	"",	"CPX", "SBC", "INC", "",
		// 0xE8   0xE9   0xEA   0xEB   0xEC   0xED   0xEE   0xEF
		   "INX", "SBC", "NOP", "SBC", "CPX", "SBC", "INC", "",

		// 0xF0   0xF1   0xF2   0xF3   0xF4   0xF5   0xF6   0xF7
		   "BEQ", "SBC", "",	"",	"",	"SBC", "INC", "",
		// 0xF8   0xF9   0xFA   0xFB   0xFC   0xFD   0xFE   0xFF
		   "SED", "SBC", "",	"",	"",	"SBC", "INC", ""
	};
}
