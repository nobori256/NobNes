//http://www.youtube.com/watch?v=IHu_OL-w5cQ
//==========================================================================
//	NESPPU 
//		APUのエミュレーションに関しては、多少のサウンドの知識が必要です。 
//
//	判明している問題
//		なんか三角波の線形カウンタが再現出来てないっぽい（マリオブラザーズのスタート直後の曲、矩形波と同じタイミングで終わらない）
//		おっそい端末での音ズレ。（そうならないように作ってるハズなんだけどなー）
//
//	ファミコンの音源について 
//		ファミコンには矩形波x2 三角波x1 ノイズx1 DPCMx1 のサウンドチャンネルが用意されています。
//		矩形波とはその名の通り、四角形をした波形で、その山と谷の長さの割合をDuty比と呼ばれる４種類から指定できます。
//
//		三角波も文字通り三角形の波形で、ノコギリの歯のような波形をしています。
//		ファミコンの最も特徴的な音であり、深みのある音色はベースや吹奏楽器の柔らかい音に多用されました。
//		音量は固定で変えることができませんが、末期にはDPCMのバグに近い挙動を利用することで、音量を変化させているソフトもありました。
//
//		ノイズはTV放送後の「ザー」というホワイトノイズの音で、２種類の波長から選ぶことができます。
//		爆発音等によく使われていました。
//		ちなみに初期型のファミコン（ボタンが四角のやつ）では短周期ノイズ（高音）は出ません。
//
//		DPCMはサンプリングした音を鳴らすことができる音源です。
//		容量も多く必要になりますし、音質はお世辞にもいいとは言い難いこともあって、初期の頃はあまり有効な使われ方をしませんでしたが、
//		後期になるととてもファミコンとは思えないような重厚なサウンドを出力するのに必須な音源となります。
//		http://www.nicovideo.jp/watch/sm11394443
//		↑このあたりに収められているソフトは、音もさる事ながら技術的にも高度な作品ばかりですので一度御覧下さい。
//		PSG音源しか搭載していない機種では、後述するPSGサンプリングと言われる手法を用いてサンプリング音を発声しているものもありました。
//
//		後期になってくると各社から多様なサウンドチップを載せたソフトが多数出現します。
//		コナミさんのVRCxシリーズや、ナムコさんのNAMCOT1xxシリーズ、サン電子さんのSunsoftx等各社競っていました。
//		特にサン電子後期の「ギミック」「バットマン」等は、プログラムの驚異的な技術と素晴らしいサウンドを堪能することができます。
//
//	・カウンタ
//		https://wiki.nesdev.com/w/index.php/APU_Frame_Counter
//		ハード的に音量や音階を変化させるためのタイミングを図るカウンタです。
//		240Hzが基準となっており、$4017のフレームレート切り替えレジスタ設定と、240Hz毎のステップ数によって、どのカウンタが減算されるかが変わります。
//		このカウンタはファミコンサウンドエミュの肝ではあるのですが、どのサイトも非常に難解であり理解するのに苦労します。
//		尚このカウンタ、240Hzで惹起されるのですがCPUやPPUと厳密には同期していないようです。（リンク先失念）
//
//		エンベロープカウンタ
//			ハードで自動的に音量を変化させる為のカウンタです 
//
//		スイープカウンタ
//			ハードで自動的に音程を変化させる為のカウンタです 
//
//		キーOFFカウンタ
//			ハードで自動的に音の出力を止める為のカウンタです 
//
//		線形カウンタ
//			三角波専用のキーOFF用カウンタです（どうも上手く再現出来ていないようです） 
//
//		ノイズカウンタ
//			ノイズの周期を切り替える為のカウンタです 
//
//		DPCMカウンタ
//			きちんと対応できてるかまだ不明（多分できてない） 
//			TODO:手っ取り早いのはスパルタンXとか 
//			2015/4/2 対応済み 
//
//	・サンプル
//		波形を構成する単位のことです。
//		例えば44.1Khzの波形は一秒間に44100バイトのデータを必要とし、このデータの事を一般的にサンプルと呼び、44100サンプルと呼んだりもします。
//		このソースの設定では PCM_PLAY_OUTRATE = 48000 としていますので、一秒間に48Kバイトのデータを作成することになります。
//		1フレームでは 48000 / 60 = 800バイト(800サンプル)です。
//		素のファミコンには５種類の音がありますので、再生するデータ数としてはさらにその５倍分のデータを作成する必要があります。
//		これら個別に作った５種類のデータは完全にwavファイルの音データであり、これらを再生機(unityの場合はAudioClipですね)に流して音を出します。
//		再生機を１つの楽器として５つ持ってもよいのですが、波形とは面白いもので、これら個別に作った５種類のデータを単純に加算して5で割ったデータを使用しても同じ音を再生することができます。
//		そうすることで１個のAudioClipで再生することも可能です。
//		これを俗に「波形の合成」と言います。
//	
//	・音の三要素
//		「音程」「音色」「音量」とを音の三要素といいます。
//		自然界の音は全てこの要素を含んでおり、ファミコンの音色を作る場合においても、これらを全て考慮して作成します。
//
//		・音程 
//		文字通り音の波です。
//		音は周期的に繰り返す波の集まりです。
//		音波はオシロスコープという機械で視認化することができ、まさに高低を繰り返す波の形状をしています。
//		この波の高いところと低いところを「１区切り」とし、その区切りが一秒に繰り返す回数のことを周波数(「Hz」ヘルツ)と言います。
//		例えば「ピアノの中央ド音（C4）の上のラ音（A4）」は440Hzとされており、波の高低の「１区切り」が一秒間に440回繰り返すことを意味しています。
//		１オクターブ高い「ラ」は880Hzで、逆に１オクターブ低い「ラ」は220Hz、と定義されています。
//		例えばピアノの鍵盤では１オクターブ間の鍵盤数１３「ラ・ラ#・シ・ド・ド#・レ・レ#・ミ・ファ・ファ#・ソ・ソ#・ラ」は鍵盤毎に同じ比率で配置されています。
//		これを「平均律」といい、一般的な楽器はこの音階で調律されています。(他にも音階を決定する指標として、純正律というものもある)
//		つまり、波形の「１区切り」の繰り返し回数が大きい程高い音程となり、低い音程の場合は繰り返し回数が少なくなるのです。
//		逆に言うと、この繰り返し回数を調整することで、音程を変えることができるわけです。

//		さて、音階が「一秒間での音の振動」で決定されることは上記の通りですが、具体的にはどうやって再現するのでしょうか？
//		ここでは具体的に「矩形波」を例にとって解説します。

//		「矩形波」とは「１区切り」を「１」と「０」のみで表す波形で、最も単純な波形と言ってもよいでしょう。
//		T_SQUARE_WAVE テーブルの「矩形波 DUTY比 50.0% 」を見ると、この32バイトのデータの中に、「１」と「０」がちょうど半分づつ配置されているのが見えると思います。
//		この１テーブルは実は「１区切り」そのものとなっており、この１区切りを一秒間に440回繰り返すことで「ラ」の音になるわけです。
//		ところがここで問題が発生します。
//		既にサンプルの項目でも触れましたが、PCMデータ44.1Khzで再生する場合、一秒に44100バイトのデータが必要です。
//		先のテーブルでは 440回x32バイト = 14,080バイト のデータにしかならないのです。
//		44100バイトを32バイトで割ると 44100バイト/32バイト = 1378.125 となり、一秒に1378回も振動してしまうことになります。
//		周波数で言うと1378Hzですから、だいたい２オクターブ上の「ファ」の音になってしまいます。
//		きちんと再生するためには、再生周波数である44100バイトを周波数で割ったサイズを「１区切り」とする必要があります。
//		44100バイト/440回 = 100.23バイト。この100バイトを「１」と「０」がちょうど半分づつになるように配置することで「中央ド音（C4）の上のラ音（A4）」とする「音程」を奏でることができるのです。
//	
//		・音色 
//		音程を左右するのが波形の繰り返し回数だというのは前項で述べましたが、音色は「波の形」で決定します。
//		ファミコンにおいては『「１」と「０」がちょうど半分づつ』という部分が音色にあたります。
//		ファミコンの音源は波形の種類そのものを変えることはできませんが、この「１」と「０」の割合を違えることによって、矩形波では４種類の音色を切り替えることができます。
//
//		T_SQUARE_WAVE テーブルをご覧いただくと、矩形波にはいくつかの種類があるのがわかると思います。「DUTY比」と書いてあるところがそれです。
//		ファミコンの矩形波は、この「DUTY比」を４種類持っています。「DUTY比 50.0%」では「１」と「０」がちょうど同じ割合。
//		「DUTY比 12.5%」では「１」はぐっと少なくなってまさに12.5%しか存在しません。
//		先の「ラ」の440Hzを引き合いに出すと。「１区切り」「約100バイト」ですから、約13個の「１」を含む波形を作ればいいことになります。
//
//		因みにファミコンの音源を称してPSG音源と呼ぶことがありますが、これは厳密には間違った用法です。本来PSG音源とは「DUTY比 50.0%」とノイズを実装している音源を指すからです。それ故に純粋なPSG音源を搭載しているSEGA MARKⅢにはDUTY比の切り替えはありません。
//		コナミさんのVRC6等は、ROM内に別の矩形波音源を搭載しており、こちらはDYTU比を8段階に変えられるものもありました。
//	  このエミュで「悪魔上伝説」をプレイしてみて下さい。
//		また、三角波については音色を切り替えることはできません。
//
//		・音量 
//		これはもう想像できると思いますが、波形の大きさを表します。
//		矩形波はそもそも「１」と「０」の２値しかとりませんが、これに音量レジスタの値かエンベロープの値を掛けたものが出力となります。
//		ファミコンの三角波には音量調節機能はありませんが、以下の仕様を利用することで、若干の音量変化を行うことができます。
//		//--
//		ファミコンの不思議として、DPCMの音量($4011の値)が大きいとき、 
//		三角波、ノイズの音量が小さくなる仕様があります。 
//		波形を0に沿わせておけば、再生終了後は0になっているので 
//		三角波などの音量をなるべく大きくしたままにできます。 
//		http://www.ddss.sakura.ne.jp/sw/makedpcm1-0-0-0/MakeDPCM_UsersManual.html
//		http://offgao.blog112.fc2.com/blog-entry-10.html
//		http://offgao.blog112.fc2.com/blog-date-201311.html
//		//--
//	
//	・PSGサンプリング(余談)
//		ファミコンにはDPCM音源という、音質は悪いもののサンプリング音を再生できる音源がありました。
//		スーパーマリオ３のパーカッションや、グラディウスⅡ等でも使われていました。
//		ところがセガ・マークⅢにはこのPCMに該当する音源は積まれていません。
//		にも関わらず、スペースハリアー等では（聞き取れるレベルではなかったものの）「GetReady!」などと喋っていました。
//	
//		当時は凄く不思議だったのですが、矩形波の特性と利用することで再現できることがわかりました。
//		矩形波は１か０の２値しかとらず、これに音量を掛けたものが出力になることは述べました。
//		TODO：
//	
//	・SSC音源（波形メモリ音源）との違い 
//		TODO：
//	
//	・FM音源との違い 
//		TODO：
//	
//==========================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;
using System.Collections.Concurrent;

//==========================================================================
//	@brief
//==========================================================================
public class NesAPU
{
	static public float SAMPLING_RATE = 48000.0f;


	public enum WaveType
	{
		SQUARE00 = 0 ,				// 矩形波１ 
		SQUARE01 ,					// 矩形波２ 
		TRIANGLE ,					// 三角波 
		NOISE ,						// ノイズ 
		DPCM ,						// DPCM 
		OTRER00 ,					// 拡張音源01 
		OTRER01 ,					// 拡張音源02 
		OTRER02 ,					// 拡張音源03 
		OTRER03 ,					// 拡張音源04 
		OTRER04 ,					// 拡張音源05 
		OTRER05 ,					// 拡張音源06 
		OTRER06 ,					// 拡張音源07 
		OTRER07 ,					// 拡張音源08 
		OTRER08 ,					// 拡張音源09 
		OTRER09 ,					// 拡張音源10 
		OTRER0A ,					// 拡張音源11 
		MAX ,
	}

	// レジスタデータ 
public RegData m_RegData;
	private	NesMain					m_NES = null;										// NES EMU本体 
	public NesCPU					m_CPU = null;										// NES CPU本体 

	public 	List<EventQue>			savedata = new List<EventQue>();


	// 生成された波形サンプルを溜めるバッファ
	public	ConcurrentQueue<float>	m_AudioOutBuffer = new ConcurrentQueue<float>();

	// 前回の同期からの経過サイクルを保持
	private	double					m_AccumulatedCycles = 0;
	public	long					m_LastSyncCycle = 0;
	private	double					m_FrameSeqAccumulator = 0;


	//==========================================================================
	// 波形テーブル 
	//==========================================================================
	private static float[,] T_SQUARE_WAVE =
	{
		// 矩形波 DUTY比 12.5% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 25.0% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 50.0% 
		// @note 所謂PSGの波形はこれにあたる 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 75.0% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},

		// 三角波の波形テーブル 
		{
			(float)(0x00)/255.0f, (float)(0x10)/255.0f, (float)(0x20)/255.0f, (float)(0x30)/255.0f,
			(float)(0x40)/255.0f, (float)(0x50)/255.0f, (float)(0x60)/255.0f, (float)(0x70)/255.0f,
			(float)(0x80)/255.0f, (float)(0x90)/255.0f, (float)(0xa0)/255.0f, (float)(0xb0)/255.0f,
			(float)(0xc0)/255.0f, (float)(0xd0)/255.0f, (float)(0xe0)/255.0f, (float)(0xf0)/255.0f,
			(float)(0xff)/255.0f, (float)(0xef)/255.0f, (float)(0xdf)/255.0f, (float)(0xcf)/255.0f,
			(float)(0xbf)/255.0f, (float)(0xaf)/255.0f, (float)(0x9f)/255.0f, (float)(0x8f)/255.0f,
			(float)(0x7f)/255.0f, (float)(0x6f)/255.0f, (float)(0x5f)/255.0f, (float)(0x4f)/255.0f,
			(float)(0x3f)/255.0f, (float)(0x2f)/255.0f, (float)(0x1f)/255.0f, (float)(0x0f)/255.0f,
		},
	};



	//==========================================================================
	// frequency limit of rectangle channels 
	// 矩形波で低音を出す場合、スイープレジスタ（$4001 $4005）に気を付けなければならない。
	// スイープレジスタの周波数変更方向が「0：下がっていく」の場合、周波数変更量の値によって、周波数レジスタの最大値が決まるからである。
	// この制限を解除するには、スイープレジスタの周波数変更方向を「1：上がっていく」にすれば対処できる。
	// しかし、これに気づかずに苦戦していた開発者はそこそこいた。
	// ちなみに、周波数レジスタの最小値は8で、7以下では鳴らない。
	// 2つの矩形波チャンネルを大音量で流すと、出力のひずみによって音が若干割れる。
	// なお、出力が分かれている三角波・ノイズ・DPCMを大音量で流しても、矩形波チャンネルに影響はない。
	//==========================================================================
	private static int[] T_FREQLIMIT =
	{
		// 周波数最大値,レジスタ値 
		0x3FF,0x555,0x666,0x71C,0x787,0x7C1,0x7E0,0x7F0,
	};



	//==========================================================================
	// キーオフカウント値 
	// キーオフされるまでの時間を計算する方法は、「キーオフカウント値/フレームレート （秒）」。
	// フレームレートは、$4017によって60Hzか48Hzかが決まる。
	// 出典:http://dic.nicovideo.jp/a/fc%E9%9F%B3%E6%BA%90
	//==========================================================================
	private static ushort[] T_KEYOFF_COUNTER =
	{
		0x05,0x7f,0x0a,0x01,0x14,0x02,0x28,0x03,
		0x50,0x04,0x1e,0x05,0x07,0x06,0x0d,0x07,
		0x06,0x08,0x0c,0x09,0x18,0x0a,0x30,0x0b,
		0x60,0x0c,0x24,0x0d,0x08,0x0e,0x10,0x0f,
	};



	//==========================================================================
	// ノイズ周波数 変換表 
	// 波形更新サイクルの計算方法は、「CPUクロック（1789772.5）/ノイズ周波数」。 
	//==========================================================================
	private static int[] T_NOISE_FREQ =
	{
		0x0002 , 0x0004 , 0x0008 , 0x0010 ,
		0x0020 , 0x0030 , 0x0040 , 0x0050 ,
		0x0065 , 0x007F , 0x00BE , 0x00FE ,
		0x017D , 0x01FC , 0x03F9 , 0x07F2 ,
	};



	//==========================================================================
	// DPCM再生レート周波数 変換表 
	// 再生レート周波数の計算方法は、「CPUクロック（1789772.5）/DPCM再生周波数」。
	//==========================================================================
	private static int[] T_DPCM_FREQ =
	{
		428,380,340,320,286,254,226,214,190,160,142,128,106,85,72,54
	};



	//==========================================================================
	// イベントキュー(各レジスタにアクセスするための実行キュー) 
	//==========================================================================
	public class EventQue
	{
		public EventQue( float cycles , ushort reg , byte value )
		{
			Cycles = cycles;
			Reg = reg;
			Value = value;
		}
		public	float			Cycles;					// 実行時サイクル 
		public	ushort			Reg;					// 対象レジスタ 
		public	byte			Value;					// 設定値 
	}



	//==========================================================================
	// チャンネルデータ 
	//==========================================================================
	public class ChannelData
	{
		public ChannelData( int channelNum )
		{
			ChannelNum = channelNum;
			Clear( false , false );

			switch( channelNum )
			{
				case 0x0000:
					RangeMin = 0x0008;
					RangeMax = 0x07FF;
				break;

				case 0x0001:
					RangeMin = 0x0008;
					RangeMax = 0x07FF;
				break;

				case 0x0002:
					RangeMin = 0x0000;
					RangeMax = 0x07FF;
				break;

				case 0x0003:
					RangeMin = 0x0000;
					RangeMax = 0x07FF;
				break;

				case 0x0004:
					RangeMin = 0x0000;
					RangeMax = 0x07FF;
				break;

				case 0x0005:
					RangeMin = 0x0000;
					RangeMax = 0x07FF;
				break;
			}
		}
		public void Clear( bool keyOff , bool envelope )
		{
			KeyOn = false;

			PulseIndex = 0;
			Freq = 0;
			PulseSkip = 0;

			Volume = 0;
			Pulse = 0;

			SweepEnable = false;
			SweepDir = false;
			SweepDeley = 0;
			SweepCounter = 0;
			SweepShift = 0;

			KeyOffEnable = keyOff;
			KeyOffCounter = 0;

			EnvelopeEnable = false;
			EnvelopeLoop = envelope;
			EnvelopeVolume = 0;
			EnvelopeVolume2 = 0;
			EnvelopeDeley = 0;
			EnvelopeCounter = 0;

			Ch4Type = false;
			NoiseCounter = 0;
			NoiseCounterMax = 0;
			Ch4ShiftReg = 0x8000;

			DeltaCounter = 0;
		}

		public	int				ChannelNum;				// チャンネル番号 

		public	bool			KeyOn;					// キーオンフラグ 

		public	float			PulseIndex;				// 参照波形インデックス 
		public	int				Freq;					// 再生周波数(レジスタ設定値) 
		public	float			PulseSkip;				// 波形テーブルスキップ値 

		public	float			Volume;					// 再生ボリューム( 0.0 ～ 1.0f ) 
		public	int				Pulse;					// 参照波形番号(矩形波のみ) 

		// スイープカウンタ 
		public	bool			SweepEnable;
		public	bool			SweepDir;
		public	int				SweepDeley;
		public	int				SweepCounter;
		public	int				SweepShift;

		// キーオフカウンタ 
		public	bool			KeyOffEnable;
		public	float			KeyOffCounter;

		public	bool			LinearCounterEnable;
		public	float			LinearCounter;

		// エンベロープ 
		public	bool			EnvelopeEnable;
		public	bool			EnvelopeLoop;
		public	float			EnvelopeVolume;
		public	float			EnvelopeVolume2;
		public	float			EnvelopeDeley;
		public	float			EnvelopeCounter;

		public	int				RangeMin;
		public	int				RangeMax;

		public	bool			Ch4Type;
		public	float			NoiseCounter;
		public	float			NoiseCounterMax;
		public	ushort			Ch4ShiftReg;



		public	bool			DPCMLoopEnable;
		public	bool			DPCMIrqEnable;
		public	float			DeltaCounter;
		public	float			DeltaCounterMax;
		public	byte			DPCMSample;
		public	byte			DPCMReadBit;

		public	ushort			DPCMAddr;
		public	ushort			DPCMRegAddr;

		public	int				DPCMLength;
		public	int				DPCMRegLength;

		public	byte			DPCMVolume;
		public	byte			DPCMRegVolume;

		public	bool			LinearCounterReload;	// $4008のbit7(Control flag)の状態を保持
		public	byte			LinearCounterInit;		// $4008の下位7bit(Reload value)を保持
	}



	//==========================================================================
	// 
	//==========================================================================
	public class RegData
	{
		// 各チャンネルのデータ 
		private	List<ChannelData>		m_ChannelData = new List<ChannelData>();

		// イベントキュー 
		public 	List<EventQue>			m_EventQue = new List<EventQue>();

		// 各レジスタ値 
		public 	byte[]					m_Reg40XX = new byte[ 0x1F ];

		// フレームレート 
		public	int						m_CntRate = 5;

		// タイムスケール 
		public	float					m_TimeScale = 1.0f;

		// フレームカウンタ 
		public	int						m_FrameCounter = 0;

		// 排他処理用 
		public	object					m_Lock = new object();


		// フレームシーケンサステップカウンタ 
		public 	int						m_Counter = -1;
		public 	float					m_EventCycles = 0;

		public 	NesMain					m_NES = null;

		//================================================
		//	@brief	レジスタ初期化 
		//================================================
		public RegData( NesMain nes )
		{
			m_NES = nes;

			for( int cnt=0 ; cnt<8 ; cnt++ )
				m_ChannelData.Add( new ChannelData( cnt ) );

			// イベントキュークリア 
			m_EventQue.Clear();
		}


		//================================================
		//	@brief	APUステータスレジスタの読み込み ($4015)
		//================================================
		public byte ReadStatus()
		{
			byte status = 0;

			// 矩形波1, 2, 三角波, ノイズ の長さカウンタが0より大きければビットを立てる
			if( m_ChannelData[ 0 ].KeyOffCounter > 0 ) status |= 0x01;
			if( m_ChannelData[ 1 ].KeyOffCounter > 0 ) status |= 0x02;
			if( m_ChannelData[ 2 ].KeyOffCounter > 0 ) status |= 0x04;
			if( m_ChannelData[ 3 ].KeyOffCounter > 0 ) status |= 0x08;

			// DPCMの残り長さが0より大きければビットを立てる
			// 実機仕様：再生すべき長さが残っている かつ キーオン状態であること
			if( m_ChannelData[ 4 ].DPCMLength > 0 && m_ChannelData[ 4 ].KeyOn ) 
			{
				status |= 0x10;
			}

			// フレームカウンタIRQ状態 (bit 6)
			if( m_NES.m_CPU.m_ApuIrqReq )status |= 0x40;

			// DPCM IRQ状態 (bit 7)
			if( m_NES.m_CPU.m_DpcmIrqReq )status |= 0x80;

			// 読み取ったらフレームIRQフラグをクリアする
			// ※DPCM IRQ(bit 7)はクリアされません（こちらは$4010の書き込み等で消える）
			m_NES.m_CPU.m_ApuIrqReq = false;

			return status;
		}

		//================================================
		//	@brief	レジスタに書く 
		//================================================
		public void Write( ushort Reg , byte value )
		{
			byte reg = (byte)( Reg & 0xFF );
			if( reg <= 0x1F )
				m_Reg40XX[ reg & 0x1F ] = value;

			int		channelNum = reg >> 2;
			switch( reg )
			{
				case 0x0000:			// $4000 矩形波CH1制御レジスタ1 
					Set_4000( 0 );
				break;

				case 0x0001:			// $4001 矩形波CH1制御レジスタ2 
					Set_4001( 0 );
				break;

				case 0x0002:			// $4002 矩形波CH1周波数値レジスタ1 
					Set_4002( 0 );
				break;

				case 0x0003:			// $4003 矩形波CH1周波数値レジスタ2 
					Set_4003( 0 );
				break;

				// 矩形波２ 
				case 0x0004:			// $4004 矩形波CH2制御レジスタ1 
					Set_4000( 1 );
				break;

				case 0x0005:			// $4005 矩形波CH2制御レジスタ2 
					Set_4001( 1 );
				break;

				case 0x0006:			// $4006 矩形波CH2周波数値レジスタ1 
					Set_4002( 1 );
				break;

				case 0x0007:			// $4007 矩形波CH2周波数値レジスタ2 
					Set_4003( 1 );
				break;

				//==========================================================================
				// FLLLLLLL 三角波 制御レジスタ（音長） 
				// L：音長 
				// 　・値が小さいほど短くなる。0で鳴らない 
				// F：音長・キーオフカウンタ有効フラグ 
				// 　・0で有効。1で鳴りっぱなし 
				//==========================================================================
				case 0x0008:			// $4008 三角波制御レジスタ 
					// bit7は「コントロールフラグ」兼「カウンター停止フラグ」
					m_ChannelData[ channelNum ].LinearCounterReload = ( ( value & 0x80 ) != 0 );
					m_ChannelData[ channelNum ].LinearCounterInit = (byte)( value & 0x7F );
				break;

				// 未使用 
				case 0x0009:			// $4009 
				break;

				//==========================================================================
				// FFFFFFFF 三角波 制御レジスタ（周波数下位） 
				// F：周波数（0-7bit）
				// 　・値が小さいほど高音になる
				// 　三角波の周波数は、矩形波と比べて1オクターブ低い。
				//==========================================================================
				case 0x000A:			// $400A 三角波周波数値レジスタ1 
				{
					m_ChannelData[2].Freq = ((m_Reg40XX[0x0B] & 0x07) << 8) | value;
					if (m_ChannelData[2].Freq >= 2)
					{
						float f = (float)NesCPU.CPU_CLOCK / (32.0f * (m_ChannelData[2].Freq + 1));
						m_ChannelData[2].PulseSkip = (32.0f * f) / NesAPU.SAMPLING_RATE;
					}
					else
					{
						m_ChannelData[2].PulseSkip = 0;
					}
				}
				break;

				//==========================================================================
				// CCCCCFFF 三角波 制御レジスタ（周波数上位・キーオン/オフ）  
				// F：周波数（8-10bit） 
				// 　・値が小さいほど高音になる 
				// C：キーオフカウント値 
				// 　・値とキーオフカウント値の関係は、下の変換表を参照 
				// このアドレスに任意の値を書くことでキーオン（音を鳴らす）できる。 
				//==========================================================================
				case 0x000B:			// $400B 三角波周波数値レジスタ2 
				{
					// 1. 周波数（Period）の更新
					// $400Aの下位8bitと、$400Bの下位3bitを結合して11bitの値を生成
					m_ChannelData[2].Freq = ((value & 0x07) << 8) | m_Reg40XX[0x0A];

					// 2. 再生周波数（スキップ値）の計算
					// 三角波の周波数公式: F = CPU_CLOCK / (32 * (Freq + 1))
					// 実機では Freq < 2 のとき、超高周波のためシーケンサが停止し、無音（または直前の電圧維持）になります
					if (m_ChannelData[2].Freq >= 2)
					{
						// 1サンプルあたりに進むテーブルインデックスを算出
						float f = (float)NesCPU.CPU_CLOCK / (32.0f * (m_ChannelData[2].Freq + 1));
						m_ChannelData[2].PulseSkip = (32.0f * f) / NesAPU.SAMPLING_RATE;
					}
					else
					{
						m_ChannelData[2].PulseSkip = 0;
					}

					// 3. 長さカウンタ（KeyOffCounter）のリロード
					// 上位5bitを使用してテーブルからカウント値を取得
					m_ChannelData[2].KeyOffCounter = T_KEYOFF_COUNTER[value >> 3];

					// 4. 線形カウンタ（LinearCounter）のリロードフラグをセット
					// これにより、次のフレームシーケンサ（240Hz/192Hz）のタイミングで
					// $4008で設定された初期値が線形カウンタにコピーされます
					m_ChannelData[2].LinearCounterReload = true;

					// 5. 状態の更新
					m_ChannelData[2].Volume = 1.0f; // 三角波は音量固定だが、フラグとしてセット
					m_ChannelData[2].Pulse = 4;	// 波形テーブルの三角波インデックスを指定
					m_ChannelData[2].KeyOn = true; // チャンネルをアクティブにする

					// ※注意：三角波は矩形波と異なり、書き込み時に位相（PulseIndex）をリセットしません。
					// これにより、周波数が激しく変化しても滑らかなスラーがかかります。				}
				}
				break;

				//==========================================================================
				// XXLERRRR ノイズ制御レジスタ（音量） 
				// R：レート
				// 　・エンベロープ有効ならエンベロープ速度の指定
				// 　　　（値が小さいほど変化が速い）
				// 　・エンベロープ無効なら音量の指定
				// 　　　（0で消音、15が最大）
				// E：エンベロープフラグ（0：有効 1：無効）
				// L：キーオフカウンタフラグ/エンベロープループフラグ
				// 　・0でキーオフカウンタ有効・エンベロープループ無効
				// 　・1でキーオフカウンタ無効・エンベロープループ有効
				// X：未使用
				//==========================================================================
				case 0x000C:			// $400C ノイズ制御レジスタ 
					Set_4000( 3 );
				break;

				// 未使用 
				case 0x000D:			// $400D 
				break;

				//==========================================================================
				// RXXXFFFF ノイズ 制御レジスタ（周波数・長/短周期） 
				// R：ノイズ周波数 
				// 　・値が小さいほど周波数が高くなる。 
				// 　・値と周波数の関係は、T_NOISE_FREQを参照 
				// X：未使用 
				// R：長周期/短周期 
				// 　・0で長周期 
				//==========================================================================
				case 0x000E:			// $400E ノイズ乱数レジスタ 
				{
					m_ChannelData[ channelNum ].Freq = T_NOISE_FREQ[ m_Reg40XX[ 0x0E ] & 0x0F ];

					// 波形更新サイクルの計算方法は、「CPUクロック（1789772.5）/ノイズ周波数」。 
					float	freq = NesCPU.CPU_CLOCK / ( m_ChannelData[ channelNum ].Freq * 2 );

					// 実際の周波数から、１周期にかかるクロック数を求め、これをカウンタとする 
					m_ChannelData[ channelNum ].NoiseCounterMax = NesCPU.CPU_CLOCK / freq;
					m_ChannelData[ channelNum ].NoiseCounter = m_ChannelData[ channelNum ].NoiseCounterMax;

					m_ChannelData[ channelNum ].Ch4Type = ( ( m_Reg40XX[ 0x0E ] & 0x80 ) != 0 )? true:false;
					m_ChannelData[ channelNum ].EnvelopeVolume = 0x0F;
				}
				break;


				//==========================================================================
				// CCCCCXXX ノイズ 制御レジスタ（キーオン/オフ） 
				// X：未使用 
				// C：キーオフカウント値 
				// 　・値とキーオフカウント値の関係は、下の変換表を参照 
				// このアドレスに任意の値を書くことでキーオン（音を鳴らす）できる。 
				//==========================================================================
				case 0x000F:			// $400F ノイズ 制御レジスタ（キーオン/オフ）  
					m_ChannelData[ channelNum ].KeyOffCounter = T_KEYOFF_COUNTER[ m_Reg40XX[ channelNum * 4 + 3 ] >> 3 ];
					m_ChannelData[ channelNum ].KeyOn = true;
				break;

				//==========================================================================
				// IRXXFFFF DPCM制御レジスタ（周波数・ループ・割り込み） 
				// F：DPCM再生周波数
				// 　・値が大きいほど速くなる。
				// 　・値と周波数の関係は、T_DPCM_FREQを参照 
				// X：未使用
				// R：ループフラグ
				// 　・0で、指定した長さ分を1回再生。再生終了後は停止。
				// 　・1で、指定した長さ分を何回も再生。
				// I：割り込み有効フラグ
				// 　・1だと、DPCM再生終了直後に割り込みが入る。
				//==========================================================================
				case 0x0010:			// $4010 DPCM制御レジスタ1 
				{
					m_ChannelData[ channelNum ].Freq = T_DPCM_FREQ[ m_Reg40XX[ 0x10 ] & 0x0F ];

					float freq = NesCPU.CPU_CLOCK / m_ChannelData[channelNum].Freq;
					m_ChannelData[ channelNum ].DeltaCounterMax = NesCPU.CPU_CLOCK / freq;
					m_ChannelData[ channelNum ].DeltaCounter = m_ChannelData[ channelNum ].DeltaCounterMax;

					m_ChannelData[ channelNum ].DPCMLoopEnable = ( ( m_Reg40XX[ 0x10 ] & 0x40 ) == 0 )? false:true;
					m_ChannelData[ channelNum ].DPCMIrqEnable = ( ( m_Reg40XX[ 0x10 ] & 0x80 ) == 0 )? false:true;
				}
				break;

				//==========================================================================
				// XFFFFFFF DPCM 制御レジスタ（デルタ初期ボリューム）
				// F：デルタ初期ボリューム
				// 　・ここで指定した値を元に加算減算を行って波形生成。
				// X：未使用
				//==========================================================================
				case 0x0011:			// $4011 DPCM制御レジスタ2 
					m_ChannelData[ channelNum ].DPCMRegVolume = (byte)( m_Reg40XX[ 0x11 ] & 0x7F );
					m_ChannelData[ channelNum ].DPCMVolume = m_ChannelData[ channelNum ].DPCMRegVolume;
				break;

				//==========================================================================
				// AAAAAAAA DPCM 制御レジスタ（データ読み込み位置） 
				// A：データ読み込み位置 
				// 　・値 * 0x40 + 0xC000 のアドレスから再生される。 
				//==========================================================================
				case 0x0012:			// $4012 DPCM制御レジスタ3 
					m_ChannelData[ channelNum ].DPCMRegAddr = (ushort)( m_Reg40XX[ 0x12 ] * 0x40 + 0xC000 );
					m_ChannelData[ channelNum ].DPCMAddr = m_ChannelData[ channelNum ].DPCMRegAddr;

					m_ChannelData[ channelNum ].DPCMSample = m_NES.m_CPU.Read08( m_ChannelData[ channelNum ].DPCMAddr );
					m_ChannelData[ channelNum ].DPCMReadBit = 0x01;
				break;

				//==========================================================================
				// LLLLLLLL DPCM 制御レジスタ（データ長） 
				// L：読み込むデータ長 
				// 　・値 * 0x10 + 1 の分まで読み込む 
				//==========================================================================
				case 0x0013:			// $4013 DPCM制御レジスタ4 
					m_ChannelData[ channelNum ].DPCMLength = (ushort)( m_Reg40XX[ 0x13 ] * 0x10 + 1 );
					m_ChannelData[ channelNum ].DPCMRegLength = m_ChannelData[ channelNum ].DPCMLength;
				break;

				case 0x0014:			// $4014 スプライトDMAレジスタ 
				break;

				//==========================================================================
				// r:IIXDNTSS
				// 読み込み時：キーオンフラグレジスタ
				// ：矩形波１ キーオン状態フラグ （キーオン中に立つ）
				// S：矩形波２ キーオン状態フラグ （キーオン中に立つ）
				// T：三角波 キーオン状態フラグ （キーオン中に立つ）
				// N：ノイズ キーオン状態フラグ （キーオン中に立つ）
				// D：DPCM 再生状態フラグ （再生中に立つ）
				// X：未使用
				// I：（割り込みフラグ）
				// 
				// w:XXXDNTSS
				// 書き込み時：チャンネル有効レジスタ
				// S：矩形波１ 有効フラグ （1で有効 0で鳴らない/停止）
				// S：矩形波２ 有効フラグ （1で有効 0で鳴らない/停止）
				// T：三角波 有効フラグ （1で有効 0で鳴らない/停止）
				// N：ノイズ 有効フラグ （1で有効 0で鳴らない/停止）
				// D：DPCM 有効フラグ （1で有効/再生開始 0で停止）
				// X：未使用
				//==========================================================================
				case 0x0015:			// $4015 音声チャンネル制御レジスタ 
				{
					// 矩形波1
					if( ( value & 0x01 ) == 0 )
					{
						m_ChannelData[0].KeyOffCounter = 0;
						m_ChannelData[0].KeyOn = false;
					}
					// 矩形波2
					if( ( value & 0x02 ) == 0 )
					{
						m_ChannelData[1].KeyOffCounter = 0;
						m_ChannelData[1].KeyOn = false;
					}
					// 三角波
					if( ( value & 0x04 ) == 0 )
					{
						m_ChannelData[2].KeyOffCounter = 0;
						m_ChannelData[2].KeyOn = false;
					}
					// ノイズ
					if( ( value & 0x08 ) == 0 )
					{
						m_ChannelData[3].KeyOffCounter = 0;
						m_ChannelData[3].KeyOn = false;
					}
					// DPCM (DPCMは少し特殊だが、まずは停止処理のみ)
					if( ( value & 0x10 ) == 0 )
					{
						m_ChannelData[4].KeyOn = false;
						m_ChannelData[4].DPCMLength = 0;
					}
					else
					{
						// DPCMのみ、0から1になった瞬間に再生を開始する
						if (!m_ChannelData[4].KeyOn)
						{
							m_ChannelData[4].KeyOn = true;
							m_ChannelData[4].DPCMAddr = m_ChannelData[4].DPCMRegAddr;
							m_ChannelData[4].DPCMLength = m_ChannelData[4].DPCMRegLength;
						}
					}
				}
				break;
	/*
				case 0x0016:			// $4016 ジョイパッド1レジスタ 
				break;
	*/
				//==========================================================================
				// UXXCCCCC 
				// フレームレート切り替えレジスタ
				// C：コントローラ状態
				// X：未使用
				// U：エンベロープ・スイープ・音長更新速度
				// 　・0で60,120,240Hz　1で48,96,192Hz
				// 　・何度も1を書き込むことで、同期を取ることが出来る。
				// このレジスタに書き込むと、カウンタベースタイマがリセットされ、カウントが0番目から始まる。
				//==========================================================================
				case 0x0017:			// $4017 ジョイパッド2レジスタ 
				{
					// 1. モードの設定 (bit 7)
					// 0: 4-step sequence (240Hz)
					// 1: 5-step sequence (192Hz)
					m_CntRate = ((value & 0x80) != 0) ? 5 : 4;

					// 2. IRQ禁止フラグの処理 (bit 6)
					// 1が書き込まれた場合、即座にAPU IRQフラグをクリアし、以降の発生を禁止する
					if ((value & 0x40) != 0)
					{
						m_NES.m_CPU.m_ApuIrqReq = false;
					}

					// 3. カウンタのリセット
					// $4017への書き込みにより、内部のフレームカウンタは即座に0リセットされます
					m_FrameCounter = 0;
					m_Counter = -1; // 内部管理用の同期カウンタもリセット

					// 4. 【重要】5ステップモード(bit 7=1)時の即時実行
					// 実機では、bit 7 に 1 を書いた直後に「全カウンタ（E, S, K, L）」が1回実行されます。
					// これにより、効果音の減衰やスイープがリセットされ、キレのある音になります。
					if (m_CntRate == 5)
					{
						EnvelopeCounterFunc(); // エンベロープ更新
						LinearCounterFunc();   // 線形カウンタ更新
						SweepCounterFunc();	// スイープ更新
						KeyOffCounterFunc();   // 長さカウンタ更新
					}
				}
				break;
/*
				// フレームカウンタ更新
				// これは実際のNESにはないコードです
				case 0x00FE:
					CounterFunc();
				break;

				// フレーム終了 
				case 0x00FF:
					m_EventCycles = 0;
					m_TimeScale = m_NES.m_TimeScale;
				break;
*/
			}
		}

		//==========================================================================
		// DDLERRRR 矩形波１ 制御レジスタ（音色・音量） 
		// R：レート 
		// ・エンベロープ有効ならエンベロープ速度の指定 
		// 　　　（値が小さいほど変化が速い）
		// ・エンベロープ無効なら音量の指定 
		// 　　　（0で消音、15が最大）
		// E：エンベロープフラグ(0：有効 1：無効） 
		// L：キーオフカウンタフラグ/エンベロープループフラグ 
		// ・0でキーオフカウンタ有効・エンベロープループ無効 
		// ・1でキーオフカウンタ無効・エンベロープループ有効 
		// D： Duty比 00：12.5%　01：25%　10：50%　11：75% 
		//==========================================================================
		public void Set_4000( int channelNum )
		{
			// エンベロープ無効 
			if( ( m_Reg40XX[ channelNum * 4 ] & 0x10 ) != 0 )
			{
				// 音量の指定（0で消音、15が最大）
				m_ChannelData[ channelNum ].EnvelopeEnable = false;
				m_ChannelData[ channelNum ].Volume = (float)( m_Reg40XX[ channelNum * 4 ] & 0x0F ) / 15.0f;
			}
			// エンベロープ有効 
			else
			{
				// エンベロープ速度の指定（値が小さいほど変化が速い）
				m_ChannelData[ channelNum ].EnvelopeEnable = true;
				m_ChannelData[ channelNum ].EnvelopeDeley = m_Reg40XX[ channelNum * 4 ] & 0x0F;
				m_ChannelData[ channelNum ].EnvelopeVolume = 0x0F;
				m_ChannelData[ channelNum ].EnvelopeCounter = m_ChannelData[ channelNum ].EnvelopeDeley;
			}

			if( ( m_Reg40XX[ channelNum * 4 ] & 0x20 ) != 0 )
			{
				// キーオフカウンタ無効・エンベロープループ有効
				m_ChannelData[ channelNum ].KeyOffEnable = false;
				m_ChannelData[ channelNum ].EnvelopeLoop = true;
			}
			else
			{
				// キーオフカウンタ有効・エンベロープループ無効
				m_ChannelData[ channelNum ].KeyOffEnable = true;
				m_ChannelData[ channelNum ].EnvelopeLoop = false;
			}

			// Duty比
			// 00：12.5%　01：25%　10：50%　11：75%
			m_ChannelData[ channelNum ].Pulse = m_Reg40XX[ channelNum * 4 ] >> 6;
		}



		//==========================================================================
		// FSSSHRRR 矩形波１ 制御レジスタ（スイープ） 
		// R：周波数変更量 
		// 　・カウント満了時に、どのくらい周波数を変更するか 
		// 　・値が小さいほど変化が大きい 
		// 　・0だと変化無し 
		// H：周波数変更方向
		// 　・0：下がっていく　1：上がっていく 
		// S：周波数変更タイマカウント数 
		// 　・値が小さいほど周波数変更頻度が高い 
		// F：スイープ有効フラグ 0：無効　1：有効 ）
		//==========================================================================
		public void Set_4001( int channelNum )
		{
			m_ChannelData[ channelNum ].SweepShift = m_Reg40XX[ channelNum * 4 + 1 ] & 0x07;
			m_ChannelData[ channelNum ].SweepDir = ( ( m_Reg40XX[ channelNum * 4 + 1 ] & 0x08 ) != 0 )? true:false;
			m_ChannelData[ channelNum ].SweepDeley = ( m_Reg40XX[ channelNum * 4 + 1 ] >> 4 ) & 0x07;
			m_ChannelData[ channelNum ].SweepEnable = ( ( m_Reg40XX[ channelNum * 4 + 1 ] & 0x80 ) != 0 )? true:false;
			m_ChannelData[ channelNum ].SweepCounter = m_ChannelData[ channelNum ].SweepDeley;
		}



		//==========================================================================
		// FFFFFFFF 矩形波１ 制御レジスタ（周波数下位） 
		// F：周波数（0-7bit）
		// 　・値が小さいほど高音になる 
		//==========================================================================
		public void Set_4002( int channelNum )
		{
			m_ChannelData[ channelNum ].Freq = ( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0x07 ) << 8 ) + m_Reg40XX[ channelNum * 4 + 2 ];

		    if( m_ChannelData[ channelNum ].Freq >= 8 )
		    {
		        float freqHz = NesCPU.CPU_CLOCK / ( 16.0f * ( m_ChannelData[ channelNum ].Freq + 1 ) );

		        // PulseSkip（速度）だけを更新し、PulseIndex（現在地）は一切触らない
		        m_ChannelData[ channelNum ].PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
		    }
		    else
		    {
		        m_ChannelData[ channelNum ].PulseSkip = 0;
		    }
	    }



		//==========================================================================
		// CCCCCFFF 矩形波１ 制御レジスタ（周波数上位・キーオン/オフ） 
		// F：周波数（8-10bit） 
		// 　・値が小さいほど高音になる 
		// C：キーオフカウント値
		// 　・値とキーオフカウント値の関係は、T_KEYOFF_COUNTERを参照 
		// ※このアドレスに任意の値を書くことでキーオン（音を鳴らす）できる。 
		//
		// 1789772.7272727272727272727272727 / ( x * 32 ) - 1
		// レジスタに設定する値 = CPUのクロック周波数 / (再生したい周波数 * 32) - 1 
		// http://hp.vector.co.jp/authors/VA042397/nes/apu.html 
		//
		// …と、書いてあるが、矩形波は三角波よりデフォルトで１オクターブ高い仕様。つまり上の式は三角波用。 
		// 矩形波は、
		// 1789772.7272727272727272727272727 / ( x * 16 ) - 1
		// の式で求める。 
		//==========================================================================
/*
		public void Set_4003( int channelNum )
		{
			// 周波数レジスタ上位 3bit を含む全 11bit を更新
		    m_ChannelData[ channelNum ].Freq = ( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0x07 ) << 8 ) + m_Reg40XX[ channelNum * 4 + 2 ];

			// 再生周波数（進み幅）を再計算
		    if( m_ChannelData[ channelNum ].Freq >= 8 )
		    {
		        float freqHz = NesCPU.CPU_CLOCK / ( 16.0f * ( m_ChannelData[ channelNum ].Freq + 1 ) );
		        m_ChannelData[ channelNum ].PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
		    }

			// キーオフカウンタ（長さカウンタ）のセット
		    m_ChannelData[ channelNum ].KeyOffCounter = T_KEYOFF_COUNTER[ m_Reg40XX[ channelNum * 4 + 3 ] >> 3 ];

			// 矩形波のキレを出すためのリセット処理（実機仕様）
			// 波形の位置を 0 に戻す（反復進行時のプチノイズ防止）
			// 矩形波は、キーオン時に波形位置がリセットされる。
			// そのため、ソフトウェアによる周波数変更で、周波数レジスタの9ビット目以降を変える場合、$4003・$4007に書き込まなければならないため、そこでキーオンしてしまい、プチノイズが出てしまう。
			// http://dic.nicovideo.jp/a/fc音源 
		     m_ChannelData[ channelNum ].PulseIndex = 0; 

			// エンベロープを最大音量にリセット
			m_ChannelData[ channelNum ].EnvelopeVolume = 0x0F;

			// キーオン（発音開始） 
			m_ChannelData[ channelNum ].KeyOn = true;
}
*/

		//==========================================================================
		// CCCCCFFF 矩形波１ 制御レジスタ（周波数上位・キーオン/オフ） 
		// $4003 / $4007
		//==========================================================================
/*
		public void Set_4003( int channelNum )
		{
			// 1. レジスタ値を反映
			// $4002(下位8bit) と $4003(上位3bit) を結合して 11bit の周波数値を更新
			m_ChannelData[ channelNum ].Freq = ( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0x07 ) << 8 ) + m_Reg40XX[ channelNum * 4 + 2 ];

			// 2. 再生周波数（PulseSkip）の再計算
			// 矩形波公式: F = CPU_CLOCK / (16 * (Freq + 1))
			// ここで正確に計算し直さないと、音程が変わった瞬間に古い周波数の「断片」が混ざります。
			if( m_ChannelData[ channelNum ].Freq >= 8 )
			{
				float freqHz = NesCPU.CPU_CLOCK / ( 16.0f * ( m_ChannelData[ channelNum ].Freq + 1 ) );
				m_ChannelData[ channelNum ].PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
			}
			else
			{
				m_ChannelData[ channelNum ].PulseSkip = 0;
			}

			// 3. 長さカウンタ（KeyOffCounter）のリロード
			// 上位5bitを使用してテーブルからカウント値を取得。
			// 悪魔城伝説のような高速な曲では、ここでのリロードが発音時間を決定します。
			m_ChannelData[ channelNum ].KeyOffCounter = T_KEYOFF_COUNTER[ m_Reg40XX[ channelNum * 4 + 3 ] >> 3 ];

			// 4. 位相（PulseIndex）の取り扱い
			m_ChannelData[ channelNum ].PulseIndex = 0; 

			// 5. エンベロープリセット
			// キーオンの瞬間、ハードウェアエンベロープを最大音量(15)に戻します。
			m_ChannelData[ channelNum ].EnvelopeVolume = 0x0F;

			// 6. 発音フラグの確定
			m_ChannelData[ channelNum ].KeyOn = true;

			// 補足: 長さカウンタが有効かどうかを bit5 から再判定しておく（安全策）
			m_ChannelData[ channelNum ].KeyOffEnable = ( ( m_Reg40XX[ channelNum * 4 ] & 0x20 ) == 0 );
		}
*/
public void Set_4003( int channelNum )
{
    // 1. 周波数更新
    m_ChannelData[ channelNum ].Freq = ( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0x07 ) << 8 ) | m_Reg40XX[ channelNum * 4 + 2 ];

    // 2. PulseSkip計算 (CPUクロック 1.7897725MHz)
    if( m_ChannelData[ channelNum ].Freq >= 8 )
    {
        float freqHz = 1789772.5f / ( 16.0f * ( m_ChannelData[ channelNum ].Freq + 1 ) );
        m_ChannelData[ channelNum ].PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
    }
    else
    {
        m_ChannelData[ channelNum ].PulseSkip = 0;
    }

    // 3. カウンタとフラグ (ここが 0 だと音が出ません)
    m_ChannelData[ channelNum ].KeyOffCounter = T_KEYOFF_COUNTER[ m_Reg40XX[ channelNum * 4 + 3 ] >> 3 ];
    m_ChannelData[ channelNum ].KeyOn = true;
    
    // ★重要：以前「震える」と言っていたので、ここはコメントアウトのまま
    // m_ChannelData[ channelNum ].PulseIndex = 0; 
}

		//================================================
		//	@brief	ハードウェアカウンタ 
		//	@note	平たく言うと240Hz毎に音量やキーOFF等のカウンタを制御する 
		//================================================
		public void CounterFunc()
		{
			// 三角波専用の線形カウンタ（Linear Counter）を更新
			// これを 240Hz タイミングで呼ばないと、三角波が鳴り止まなくなります。
			LinearCounterFunc();


			// ハードウェアエンベロープ制御 
			// FC音源の矩形波・ノイズチャンネルでは、音量をハードウェアで減衰させることが出来る。
			// ただし初期ボリュームは最大固定。また、音量をハードウェアで増幅させることは出来ない。
			// 
			// カウンタのベースは240Hz。それぞれのカウンタは、以下の表のタイミングで更新される。
			// 　・0で60,120,240Hz　1で48,96,144,192Hz
			// エンベロープカウンタ：E　スイープカウンタ：S　キーオフカウンタ：KL
			// |4017H 7bit|   0|   1|   2|   3|   4|   5|   6|   7|   8|   9|  10|
			// |		 0|(休)|   E| ESK|   E| ESK|   E| ESK|   E| ESK|   E| ESK|
			// |		 1|   E| ESK|   E| ESK|(休)|   E| ESK|   E| ESK|(休)|   E|
			//
			// $4017に書き込むと、カウンタベースタイマがリセットされ、カウントが0番目から始まる。
			// $4017-7bitを1にした場合、1/60秒（1フレーム分）経つと休むので、その間に$4017に書き込むことで、VBlankとの同期が取れる。 スイープを有効活用した効果音を鳴らす際に非常に有効。
			// たとえば、任天堂前期ソフトの効果音の一部（ドンキーコングJr・マリオブラザーズのやられ音等）は、ちゃんと同期を取らないと出せない。
			// http://dic.nicovideo.jp/a/fc音源
			// 
			// NES のエンベロープは初期ボリュームが 15（最大）固定で、x/240 秒(x=1～16)ごとに 1 ずつ減っていく仕様です。
			// 一番短いエンベロープでは、 1/240（秒） * 15（音量）で、0.0625秒で終わります 

			// $4017のbit7でモード判定 (0: 4ステップ, 1: 5ステップ)
			// m_CntRate == 4 (240Hzベース) / m_CntRate == 5 (192Hzベース)

			if( m_CntRate == 4 )
			{
				// --- 4ステップモード (Sequence: 0, 1, 2, 3) ---
				int step = m_FrameCounter % 4;
				m_FrameCounter++;

				switch( step )
				{
					case 0: // Step 1
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
					break;

					case 1: // Step 2
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
						SweepCounterFunc();	// S
						KeyOffCounterFunc();   // K
					break;

					case 2: // Step 3
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
					break;

					case 3: // Step 4
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
						SweepCounterFunc();	// S
						KeyOffCounterFunc();   // K

						// 4ステップモードの最後でIRQを発生させる
						// $4017のbit6 (IRQ disable) が 0 の時のみ
						if( ( m_Reg40XX[ 0x17 ] & 0x40 ) == 0 )
						{
							m_NES.m_CPU.m_ApuIrqReq = true;
						}
						break;
				}
			}
			else
			{
				// --- 5ステップモード (Sequence: 0, 1, 2, 3, 4) ---
				int step = m_FrameCounter % 5;
				m_FrameCounter++;

				switch( step )
				{
					case 0: // Step 1
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
					break;

					case 1: // Step 2
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
						SweepCounterFunc();	// S
						KeyOffCounterFunc();   // K
					break;

					case 2: // Step 3
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
					break;

					case 3: // Step 4
						// (休止) 何もしない
					break;

					case 4: // Step 5
						EnvelopeCounterFunc(); // E
						LinearCounterFunc();   // L
						SweepCounterFunc();	// S
						KeyOffCounterFunc();   // K
					break;
				}
				// 5ステップモードではIRQは発生しない
			}
		}


		//================================================
		//	@brief	ノイズ・ADPCMカウンター制御  
		//================================================
		public void OtherCounterFunc( float elapsedCycle )
		{
			// ノイズカウンター演算 
			// ノイズ音の周波数は、線形帰還シフトレジスタによる擬似乱数で出ている。 
			//
			// RP2A03無印（ボタンが四角い初期型ファミコン時代）では、低周期ノイズが出せない。また、一番低いノイズ音を出そうとしても、一つ上の周波数と同じノイズ音が出てしまう。
			// ノイズは、キーオンしてもレジスタが初期化されない。そのため、鳴らすたびに音が違う。
			// 低周期ノイズは、長周期ノイズを鳴らすと音が変わってしまう。
			// http://dic.nicovideo.jp/a/fc音源 
			if( m_ChannelData[ (int)WaveType.NOISE ].KeyOn )
			{
				m_ChannelData[ (int)WaveType.NOISE ].NoiseCounter -= elapsedCycle;
				if( m_ChannelData[ (int)WaveType.NOISE ].NoiseCounter < 0 )
				{
					m_ChannelData[ (int)WaveType.NOISE ].NoiseCounter += m_ChannelData[ (int)WaveType.NOISE ].NoiseCounterMax;
					m_ChannelData[ (int)WaveType.NOISE ].Ch4ShiftReg >>= 1;
					m_ChannelData[ (int)WaveType.NOISE ].Ch4ShiftReg |= (ushort)( ( ( m_ChannelData[ (int)WaveType.NOISE ].Ch4ShiftReg ^ ( m_ChannelData[ (int)WaveType.NOISE ].Ch4ShiftReg >> ( m_ChannelData[ (int)WaveType.NOISE ].Ch4Type? 6:1 ) ) ) & 1 ) << 15 );
				}
			}

			if ( m_ChannelData[ (int)WaveType.DPCM ].KeyOn )
			{
				m_ChannelData[ (int)WaveType.DPCM ].DeltaCounter -= elapsedCycle;
				if( m_ChannelData[ (int)WaveType.DPCM ].DeltaCounter < 0 )
				{
					m_ChannelData[ (int)WaveType.DPCM ].DeltaCounter += m_ChannelData[ (int)WaveType.DPCM ].DeltaCounterMax;

					// (波形生成ロジックは中略)

					m_ChannelData[ (int)WaveType.DPCM ].DPCMReadBit <<= 1;
					if( m_ChannelData[ (int)WaveType.DPCM ].DPCMReadBit == 0x00 ) // 8bit読み終わった
					{
						m_ChannelData[ (int)WaveType.DPCM ].DPCMReadBit = 0x01;

						// アドレス更新
						if( m_ChannelData[ (int)WaveType.DPCM ].DPCMAddr == 0xFFFF )
							m_ChannelData[ (int)WaveType.DPCM ].DPCMAddr = 0x8000;
						else
							m_ChannelData[ (int)WaveType.DPCM ].DPCMAddr += 1;
						m_ChannelData[ (int)WaveType.DPCM ].DPCMSample = m_NES.m_CPU.Read08( m_ChannelData[ (int)WaveType.DPCM ].DPCMAddr );

						// 長さの減算
						if( m_ChannelData[ (int)WaveType.DPCM ].DPCMLength > 0 )
						{
							m_ChannelData[ (int)WaveType.DPCM ].DPCMLength -= 1;
						}

						// 長さが 0 になった時の処理
						if( m_ChannelData[ (int)WaveType.DPCM ].DPCMLength <= 0 )
						{
							if( m_ChannelData[ (int)WaveType.DPCM ].DPCMLoopEnable )
							{
								// ループ有効：レジスタから値をリロードして継続
								m_ChannelData[ (int)WaveType.DPCM ].DPCMAddr = m_ChannelData[ (int)WaveType.DPCM ].DPCMRegAddr;
								m_ChannelData[ (int)WaveType.DPCM ].DPCMLength = m_ChannelData[ (int)WaveType.DPCM ].DPCMRegLength;
							}
							else
							{
								// ループ無効：完全に停止
								m_ChannelData[ (int)WaveType.DPCM ].KeyOn = false;

								// IRQが有効ならCPUに通知
								if ( m_ChannelData[ (int)WaveType.DPCM ].DPCMIrqEnable )
								{
									m_NES.m_CPU.m_DpcmIrqReq = true;
								}
							}
						}
					}
				}
			}
		}



		//==========================================================================
		// @brief	キーＯＦＦカウンター演算 
		//==========================================================================
		private void KeyOffCounterFunc()
		{
			for( int channelNum=0 ; channelNum<4 ; channelNum++ ) // DPCM(4)以外
			{
				ChannelData channelData = m_ChannelData[ channelNum ];

				// $4015で無効化されている、またはエンベロープループ(LengthCounter停止)時は減算しない
				if( !channelData.KeyOffEnable )
					continue;

				if ( channelData.KeyOffCounter > 0 )
				{
					channelData.KeyOffCounter -= 1;
					if ( channelData.KeyOffCounter == 0 )
					{
						// カウンタが0になったら音を止める
						// ※KeyOnをfalseにするより、Render側でCounterを見て消音するのが実機に近い
					}
				}
			}
		}



		//==========================================================================
		// @brief	エンベロープカウンター演算 
		//==========================================================================
		private void EnvelopeCounterFunc()
		{
			for( int channelNum=0 ; channelNum<5 ; channelNum++ )
			{
				// スイープカウンタがあるのは矩形波とノイズのみ
				if ((channelNum == 2) || (channelNum == 4))
					continue;
				ChannelData channelData = m_ChannelData[ channelNum ];

				// キーオフ時は何もしない
				if( !channelData.KeyOn )
					continue;

				if( channelData.EnvelopeEnable )
				{
					channelData.EnvelopeCounter -= 1;
					if( channelData.EnvelopeCounter <= 0 )
					{
						// カウンタリセット 
						channelData.EnvelopeCounter = channelData.EnvelopeDeley;

						channelData.EnvelopeVolume -= 1;
						if( channelData.EnvelopeVolume <= 0 )
						{
							if( channelData.EnvelopeLoop )
								channelData.EnvelopeVolume = 0x0F;
							else
								channelData.EnvelopeVolume = 0x00;
						}
					}
				}
			}
		}



		//==========================================================================
		// @brief	線形カウンター演算 
		// @note	三角波専用のカウンター 
		//==========================================================================
		private void LinearCounterFunc()
		{
			ChannelData channelData = m_ChannelData[(int)WaveType.TRIANGLE];

			// 1. リロードフラグがセットされている場合、カウンタをリセット
			if (channelData.LinearCounterReload)
			{
				channelData.LinearCounter = channelData.LinearCounterInit;
			}
			// 2. 0でなければ1減らす
			else if (channelData.LinearCounter > 0)
			{
				channelData.LinearCounter -= 1;
			}

			// 3. コントロールフラグ(bit7)が0の場合のみ、リロードフラグをクリアする
			// これが重要：1の間はリロードされ続ける（＝減算が始まらない）ため、鳴りっぱなしになる
			if ((m_Reg40XX[0x08] & 0x80) == 0)
			{
				channelData.LinearCounterReload = false;
			}
		}



		//==========================================================================
		// @brief	スイープカウンター演算 
		//==========================================================================
		private void SweepCounterFunc()
		{
			for( int channelNum=0 ; channelNum<2 ; channelNum++ )
			{
				ChannelData channelData = m_ChannelData[ channelNum ];

				// キーオフ中、またはスイープ無効なら何もしない
				if( !channelData.KeyOn || !channelData.SweepEnable || ( channelData.SweepShift == 0 ) )
				{
					continue;
				}

				channelData.SweepCounter -= 1;
				if( channelData.SweepCounter <= 0 )
				{
					channelData.SweepCounter = channelData.SweepDeley + 1; // リロード

					int nextFreq = channelData.Freq;
					int delta = nextFreq >> channelData.SweepShift;

					// 周波数変更方向 (Dir 1:上がっていく/音程は下がる, 0:下がっていく/音程は上がる)
					// ※実機の $4001 bit3 の解釈：1で加算(Freq増=低音)、0で減算(Freq減=高音)
					if( channelData.SweepDir ) 
					{
						// CH1は 1の補数(-delta-1)、CH2は 2の補数(-delta)
						nextFreq -= ( channelNum == 0 ) ? (delta + 1) : delta;
					}
					else 
					{
						nextFreq += delta;
					}

					// ★重要：上限・下限チェック
					// 周波数が 8 未満、またはスイープ後の結果が 0x7FF を超える場合、
					// 実機ではスイープユニットがそのチャンネルを強制消音します。
					if( nextFreq < 8 || nextFreq > 0x7FF )
					{
						channelData.PulseSkip = 0;
						// Freq自体は更新しない（音だけ止める）
					}
					else
					{
						channelData.Freq = nextFreq;

						// ★重要：矩形波の正しい周波数計算式 (/16) で PulseSkip を即座に更新
						// ここが /32 のままだと、スイープ中に音程が壊れます。
						float freqHz = ( NesCPU.CPU_CLOCK / ( 16.0f * ( channelData.Freq + 1 ) ) );
						channelData.PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;

						// レジスタ配列にも書き戻しておく（他の処理との同期用）
						m_Reg40XX[ channelNum * 4 + 2 ] = (byte)( channelData.Freq & 0xFF );
						m_Reg40XX[ channelNum * 4 + 3 ] = (byte)( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0xF8 ) | ( ( channelData.Freq >> 8 ) & 0x07 ) );
					}
				}
			}
		}
/*
		private void SweepCounterFunc()
		{
			for( int channelNum=0 ; channelNum<2 ; channelNum++ )
			{
				ChannelData channelData = m_ChannelData[ channelNum ];

				if( !channelData.KeyOn )
					continue;

				// まず現在の周波数で下限チェック ($008未満は無音)
				// 高音側の限界。これ未満は実機ではパルス波として成立しないため消音される
				if ( channelData.Freq < 8 )
				{
					channelData.PulseSkip = 0;
					continue;
				}

				// スイープ処理 
				// スイープ有効フラグがセットされている && スイープシフト量が0ではない 
				if( channelData.SweepEnable && ( channelData.SweepShift != 0 ) )
				{
					channelData.SweepCounter -= 1;
					if( channelData.SweepCounter <= 0 )
					{
						channelData.SweepCounter = channelData.SweepDeley + 1; // リロード

						int nextFreq = channelData.Freq;
						int delta = nextFreq >> channelData.SweepShift;

						// 周波数上昇 (Period減少)
						if( channelData.SweepDir ) 
						{
							// CH1は -delta - 1, CH2は -delta
							nextFreq -= ( channelNum == 0 ) ? (delta + 1) : delta;
						}
						// 周波数下降 (Period増加)
						else 
						{
							nextFreq += delta;
						}

						// 上限・下限の最終チェック ---
						if( nextFreq < 8 || nextFreq > 0x7FF )
						{
							// 範囲外なら音を止める (Freqは更新せず、再生を停止させる)
							channelData.PulseSkip = 0;
						}
						else
						{
							// 範囲内なら周波数を更新
							channelData.Freq = nextFreq;

							// レジスタ値にも反映
							m_Reg40XX[ channelNum * 4 + 2 ] = (byte)( channelData.Freq & 0xFF );
							m_Reg40XX[ channelNum * 4 + 3 ] = (byte)( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0xF8 ) | ( ( channelData.Freq >> 8 ) & 0x07 ) );

							// 再生用スキップ値を再計算
							float freqHz = ( NesCPU.CPU_CLOCK / ( channelData.Freq + 1 ) ) / 16.0f;
							channelData.PulseSkip = 32.0f / (NesAPU.SAMPLING_RATE / freqHz);
						}
					}
				}
				else
				{
					// スイープ無効時でも、Periodが上限を超えていないか再確認が必要な場合がある
					// (通常は書き込み時にチェックされるが、安全のため)
					float freqHz = ( NesCPU.CPU_CLOCK / ( channelData.Freq + 1 ) ) / 16.0f;
					channelData.PulseSkip = 32.0f / (NesAPU.SAMPLING_RATE / freqHz);
				}
			}
		}
*/


		//================================================
		//	@brief	経過時間からキューを取得する (RegDataクラス内)
		//	@note	引数の Cycles 時刻までのイベントを実行します。
		//================================================
		public void GetEventQue( float Cycles )
		{
			// サウンドはスレッドで呼ばれているっぽいので排他処理を行う 
			lock( m_Lock )
			{
				try
				{
					// 実行すべき時刻に達しているキューを繰り返す 
					while( m_EventQue.Count > 0 )
					{
						// まだ実行時刻に達していない場合は抜ける
						if( Cycles < m_EventQue[ 0 ].Cycles)
							break;

						// レジスタ書き込み実行
						Write( m_EventQue[ 0 ].Reg , m_EventQue[ 0 ].Value );
						
						// ここで Cycles = 0 にすると SyncAudio のループが壊れるため、
						// 0xFF (フレーム終了) によるリセットはここでは行わない。
						
						m_EventQue.RemoveAt( 0 );
					}
				}
				catch( System.Exception ex )
				{
					UnityEngine.Debug.Log( "不明なエラー:" + ex.Message );
				}
			}
		}

		//================================================
		//	@brief	指定矩形波チャンネルのWAVEデータを作成します 
		//	@param	チャンネル番号 
		//	@return	値 
		//================================================
		public float RenderWaveSQUARE( int channelNum )
		{
			ChannelData channelData = m_ChannelData[ channelNum ];
			
			// 消音条件を整理：
			// 1. KeyOnフラグが落ちている
			// 2. 長さカウンタ(KeyOffCounter)が 0
			// 3. 周波数レジスタ(Freq)が 8 未満（実機仕様：高すぎて聞こえない音は出さない）
			// 4. PulseSkip が 0 (スイープ等で消音状態)
			if( !channelData.KeyOn || channelData.KeyOffCounter <= 0 || channelData.Freq < 8 || channelData.PulseSkip <= 0 )
			{
				return 0;
			}

			int index = (int)( channelData.PulseIndex ) & 0x1f;

			float sample = 0;

			// 周波数が有効範囲内の時だけ波形を生成
			if( ( channelData.Freq >= channelData.RangeMin ) && ( channelData.Freq <= channelData.RangeMax ) )
			{
				float vol = channelData.EnvelopeEnable ? (channelData.EnvelopeVolume / 15.0f) : channelData.Volume;
				sample = T_SQUARE_WAVE[channelData.Pulse, index] * vol;
			}

			// 位相を進める
			channelData.PulseIndex += channelData.PulseSkip;
			if( channelData.PulseIndex >= 32.0f )
				channelData.PulseIndex -= 32.0f;

			return sample;
		}

		//================================================
		//	@brief	三角波チャンネルのWAVEデータを作成します 
		//	@return	値 
		//================================================
		public float RenderWaveTRIANGRE()
		{
			ChannelData channelData = m_ChannelData[(int)WaveType.TRIANGLE];
			int index = (int)(channelData.PulseIndex) & 0x1f;

			// 消音条件：長さカウンタ or 線形カウンタが0、または周波数が高すぎる(Freq < 2)
			bool isSilence = (channelData.LinearCounter == 0) || (channelData.KeyOffCounter == 0) || (channelData.Freq < 2);

			float sample = T_SQUARE_WAVE[4, index]; // インデックスに基づいた現在の波形値

			if (channelData.KeyOn && !isSilence)
			{
				// 動作中のみ位相を進める
				channelData.PulseIndex += channelData.PulseSkip;
				if (channelData.PulseIndex >= 32.0f) channelData.PulseIndex -= 32.0f;
			}
			// 停止中も sample を返し続ける（＝現在の電圧を維持）
			return sample * channelData.Volume;
		}



		//================================================
		//	@brief	ノイズチャンネルのWAVEデータを作成します 
		//	@return	値 
		//================================================
		public float RenderWaveNOISE()
		{
			// キー音中であり再生周波数が範囲内の時 
			ChannelData channelData = m_ChannelData[ (int)WaveType.NOISE ];
			if( channelData.KeyOn )
			{
				float			sample = -0.5f;
				if( ( channelData.Freq >= channelData.RangeMin ) && ( channelData.Freq <= channelData.RangeMax ) )
				{
					if( !channelData.EnvelopeEnable )
						sample = ( 1 - ( channelData.Ch4ShiftReg & 0x01 ) ) * channelData.Volume;
					else
						sample = ( 1 - ( channelData.Ch4ShiftReg & 0x01 ) ) * ( channelData.EnvelopeVolume / 15.0f );
				}
				return ( sample / 2.0f );
			}
			return 0;
		}



		//================================================
		//	@brief	DPCMチャンネルのWAVEデータを作成します 
		//	@return	値 
		//================================================
		public float RenderDPCM()
		{
			return (float)(m_ChannelData[(int)WaveType.DPCM].DPCMVolume) / 64.0f * 2.0f;
		}
	}


	public void Init( NesMain _nes , NesCPU _6502 )
	{
		m_NES = _nes;
		m_CPU = _6502;

		m_RegData = new RegData( m_NES );
	}

	// --- クラスメンバ変数 ---
	private int m_nLastUpdateCycle = 0; 

	//==========================================================================
	//	@brief	APUの更新処理
	//	@note	CPUのメインループ（Run内）から、各ラインの同期タイミングで呼ばれます。
	//==========================================================================
	public void Update( int Cycles )
	{
		// 1. フレーム跨ぎの検知
		// Cycles(引数) が APU内部で保持している前回値より小さければ、
		// CPU側で 0 リセットが起きたと判断し、APU側の時計も 0 に戻す。
		// これを忘れると SyncAudio 内の delta が負になり、1フレーム無音になります。
		if ( Cycles < m_nLastUpdateCycle ) 
		{
			m_nLastUpdateCycle = 0;
			m_LastSyncCycle = 0; 
		}

		// 2. フレームカウンタ (0xFE) の更新
		// CPUクロックを1フレームの4分割（約240Hz）で割り、ステップを判定します。
		int counter = (int)( Cycles / ( NesCPU.CPU_CLOCK_PER_FRAME / 4 ) );
		
		// カウンタが巻き戻った（新しいフレームに入った）際の処理
		if ( counter < m_RegData.m_Counter ) m_RegData.m_Counter = -1;

		if( counter != m_RegData.m_Counter )
		{
			m_RegData.m_Counter = counter;
			
			// フレームシーケンサを動かすためのイベントをキューに追加
			AddEvent( Cycles , 0xFE , 0 );
			
			// キューの管理（前回の List 構造に合わせる）
			// 溜まりすぎた場合にクリアしてメモリを保護します。
			lock( m_RegData.m_Lock )
			{
				if( m_RegData.m_EventQue.Count >= 20000 )
				{
					m_RegData.m_EventQue.Clear();
				}
			}
		}

		// 3. 最後に今回処理したサイクルを保存
		m_nLastUpdateCycle = Cycles;
	}

	//==========================================================================
	//	@brief	イベントの追加
	//	@param	Cycles	実行サイクル
	//	@param	Reg		対象レジスタアドレス
	//	@param	Value	書き込み値
	//==========================================================================
	public void AddEvent( int Cycles , ushort Reg , byte Value )
	{
		// 実行サイクル、レジスタ、値をセットしてキューへ
		NesAPU.EventQue ev = new NesAPU.EventQue( (float)Cycles, Reg, Value );

		lock( m_RegData.m_Lock )
		{
			m_RegData.m_EventQue.Add( ev );
		}
	}

	//==========================================================================
	//	@brief	オーディオ同期と波形生成 (安定動作・復旧版)
	//==========================================================================
	public void SyncAudio(long cpuCycle)
	{
		if (m_AudioOutBuffer.Count > 2400)
	    {
	        while (m_AudioOutBuffer.TryDequeue(out _)) ; 
	    }
    	// 1. フレーム跨ぎのリセット対応
		// cpuCycleが0に戻った時、APUの基準も0に戻さないと delta が負になり無音になります。
		if (cpuCycle < m_LastSyncCycle)
		{
			m_LastSyncCycle = 0;
			m_AccumulatedCycles = 0;
			m_FrameSeqAccumulator = 0;
		}

		long delta = cpuCycle - m_LastSyncCycle;
		if (delta <= 0) return;

		// 2. 【最重要】このフレームで溜まったレジスタ書き込み(0x4000～)をすべて実行
		// ループの外で一括適用することで、イベントの取りこぼしやフリーズを防ぎます。
		m_RegData.GetEventQue((float)cpuCycle);

		m_AccumulatedCycles += (double)delta;
		
		// 3. フレームシーケンサ同期 (240Hz/192Hz)
		// エンベロープ、スイープ、長さカウンタの更新。
		m_FrameSeqAccumulator += (double)delta;
		double cyclesPer240Hz = NesCPU.CPU_CLOCK / 240.0;
		while (m_FrameSeqAccumulator >= cyclesPer240Hz) {
			m_RegData.CounterFunc(); 
			m_FrameSeqAccumulator -= cyclesPer240Hz;
		}

		// ノイズやDPCMの進捗更新
		m_RegData.OtherCounterFunc((float)delta);
		m_LastSyncCycle = cpuCycle;

		// 4. サンプル生成ループ
		// すでにレジスタ値は確定しているので、あとはバッファを埋めるだけです。
		double cyclesPerSample = NesCPU.CPU_CLOCK / (double)SAMPLING_RATE;
		
		while (m_AccumulatedCycles >= cyclesPerSample)
		{
			var rd = m_RegData;
			float s0 = rd.RenderWaveSQUARE(0);
			float s1 = rd.RenderWaveSQUARE(1);
			float s2 = rd.RenderWaveTRIANGRE();
			float s3 = rd.RenderWaveNOISE();
			float s4 = rd.RenderDPCM();

			float exSound = 0;
			if (m_NES.m_Mapper != null) {
//				exSound = m_NES.m_Mapper.SoundFunc((float)cpuCycle);
			}

			// 合成
//			float mixed = (s0 + s1) * 0.35f + (s2 * 0.4f) + (s3 * 0.3f) + (s4 * 0.4f) + (exSound * 0.4f);
			float mixed = s0;
			
			// バッファ投入
			m_AudioOutBuffer.Enqueue(mixed * 0.15f);

			m_AccumulatedCycles -= cyclesPerSample;
		}
	}

	public void ResetFrameSync()
	{
		m_LastSyncCycle = 0;
		m_AccumulatedCycles = 0;
		m_FrameSeqAccumulator = 0;
	}

}
