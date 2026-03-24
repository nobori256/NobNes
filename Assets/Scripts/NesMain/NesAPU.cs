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
	private	double					m_NextSampleTargetCycle = 0;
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
//			NoiseCounter = 0;
//			NoiseCounterMax = 1;
//			NoiseShiftReg = 0;
			Ch4ShiftReg = 0x8000;

//			DeltaCounter = 0;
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
		public	float			TriangleFadeVol = 0.0f;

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
//		public	float			NoiseCounter;
//		public	float			NoiseCounterMax;
//		public	int				NoiseShiftReg;
		public	ushort			Ch4ShiftReg;



		public	bool			DPCMLoopEnable;
		public	bool			DPCMIrqEnable;
//		public	float			DeltaCounter;
//		public	float			DeltaCounterMax;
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

		public	bool			LinearReloadFlag;	// 三角波用：リロード待機フラグ
	}


	//----------------------------------------------------------------------
	//	@brief	CPUから呼ばれるレジスタ書き込み入口
	//----------------------------------------------------------------------
	public void Write( ushort Reg , byte value )
	{
		if ( m_RegData == null || m_CPU == null ) return;

		SyncAudio( m_CPU.CPU_CYCLE ); 

		lock( m_RegData.m_Lock )
		{
			// QUEを通さず即座にレジスタを更新
			m_RegData.Write( Reg , value );
		}
	}

	//==========================================================================
	// 
	//==========================================================================
	public class RegData
	{
		// 各チャンネルのデータ 
		public	List<ChannelData>		m_ChannelData = new List<ChannelData>();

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
					m_ChannelData[2].LinearReloadFlag = true;

					// 5. 状態の更新
					m_ChannelData[2].Volume = 1.0f; // 三角波は音量固定だが、フラグとしてセット
					m_ChannelData[2].Pulse = 4;	// 波形テーブルの三角波インデックスを指定
					m_ChannelData[2].KeyOn = true; // チャンネルをアクティブにする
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
					// bit0-3: 周波数インデックスから周期を取得
					m_ChannelData[ channelNum ].Freq = T_NOISE_FREQ[ m_Reg40XX[ 0x0E ] & 0x0F ];

					// bit7: 短周期モードフラグの更新
					m_ChannelData[ channelNum ].Ch4Type = ( ( m_Reg40XX[ 0x0E ] & 0x80 ) != 0 ) ? true : false;

					// 即時同期用の増分（1サンプルあたりにシフトレジスタを何回進めるか）を計算
					// ノイズのクロックソースは CPU_CLOCK 直結
					float freqHz = NesCPU.CPU_CLOCK / m_ChannelData[ channelNum ].Freq;
					m_ChannelData[ channelNum ].PulseSkip = freqHz / NesAPU.SAMPLING_RATE;

					// エンベロープ用初期ボリュームの設定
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
					// 周波数インデックスから周期（CPUクロック数）を取得
					int period = T_DPCM_FREQ[ value & 0x0F ];
					m_ChannelData[ channelNum ].Freq = period;

					// 1サンプルあたりに進むビット数を計算
					// DPCM は 1ステップ = period クロック
					float freqHz = ( float )NesCPU.CPU_CLOCK / ( float )period;
					m_ChannelData[ channelNum ].PulseSkip = freqHz / NesAPU.SAMPLING_RATE;

					m_ChannelData[ channelNum ].DPCMLoopEnable = ( ( value & 0x40 ) != 0 );
					m_ChannelData[ channelNum ].DPCMIrqEnable = ( ( value & 0x80 ) != 0 );				}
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
					m_Reg40XX[ 0x17 ] = value;

					// bit7: カウントレート設定 (0:4ステップ / 1:5ステップ)
					m_CntRate = ( ( value & 0x80 ) != 0 ) ? 5 : 4;

					// 内部ステップを 0 にリセット
					m_FrameCounter = 0;

					// 実機仕様：$4017への書き込み直後、即座に全カウンタを1回更新する
					// これにより、VBlankとの同期や効果音の立ち上がりが正確になる
					if( ( value & 0x80 ) != 0 )
					{
						// 5ステップモード時は全カウンタを更新
						EnvelopeCounterFunc();
						LinearCounterFunc();
						SweepCounterFunc();
						KeyOffCounterFunc();
					}
				}
				break;
			}
		}


		//==========================================================================
		// DDLERRRR 矩形波１ 制御レジスタ（音色・音量） 
		// R：レート 
		// ・エンベロープ有効ならエンベロープ速度の指定 
		// 　　　（値が小さいほど変化が速い）
		//  　　　レジスタに書かれた値 $n$ に対して、実際の更新周期は $n+1$ 回のクロックごとになる
		//  　　　つまり、0 を書いたときが最短周期（最速）で、15 を書いたときが最長周期（最遅）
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
			// エンベロープ無効 / 有効の判定
			if( ( m_Reg40XX[ channelNum * 4 ] & 0x10 ) != 0 )
			{
				// 固定音量モード：下位4bit (0-15) を直接音量として使用
				m_ChannelData[ channelNum ].EnvelopeEnable = false;
				m_ChannelData[ channelNum ].Volume = (float)( m_Reg40XX[ channelNum * 4 ] & 0x0F ) / 15.0f;
			}
			else
			{
				// エンベロープモード：下位4bit は「減衰速度（Deley）」の更新のみ
				// リセットは $4003 書き込み時（キーオン時）のみ行うのが実機仕様です。
				m_ChannelData[ channelNum ].EnvelopeEnable = true;
				m_ChannelData[ channelNum ].EnvelopeDeley = m_Reg40XX[ channelNum * 4 ] & 0x0F;
			}

			// 長さカウンタ有効/無効 と エンベロープループの判定 (bit 5)
			if( ( m_Reg40XX[ channelNum * 4 ] & 0x20 ) != 0 )
			{
				// キーオフカウンタ（長さカウンタ）無効・エンベロープループ有効
				m_ChannelData[ channelNum ].KeyOffEnable = false;
				m_ChannelData[ channelNum ].EnvelopeLoop = true;
			}
			else
			{
				// キーオフカウンタ（長さカウンタ）有効・エンベロープループ無効
				m_ChannelData[ channelNum ].KeyOffEnable = true;
				m_ChannelData[ channelNum ].EnvelopeLoop = false;
			}

			// Duty比 (音色) 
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
		//
		// ※このアドレスへの書き込みは「キーオン（発音開始）」トリガーとなる。
		// 　1. 長さカウンタ（C）がリロードされる。
		// 　2. エンベロープがリセットされる（音量が最大15に戻る）。
		// 　3. 波形の位相（PulseIndex）がリセットされる（0に戻る）。
		//
		//【周波数計算式】
		// 1789772.7272727272727272727272727 / ( x * 32 ) - 1
		// レジスタに設定する値 = CPUのクロック周波数 / (再生したい周波数 * 32) - 1 
		// http://hp.vector.co.jp/authors/VA042397/nes/apu.html 
		//
		// …と、書いてあるが、矩形波は三角波よりデフォルトで１オクターブ高い仕様。つまり上の式は三角波用。 
		// 矩形波は、
		// 1789772.72… / ( 16 * ( x + 1 ) ) = 再生周波数(Hz)
		// ※ x = レジスタに設定する11bitの値（$4002と$4003のFを合わせたもの）
		//
		// 三角波の場合は分母が 32 になり、矩形波より1オクターブ低くなる。
		// 1789772.72… / ( 32 * ( x + 1 ) ) = 再生周波数(Hz)
		//==========================================================================
		public void Set_4003( int channelNum )
		{
			// レジスタ値を反映
			// $4002(下位8bit) と $4003(上位3bit) を結合して 11bit の周波数値を更新
		    m_ChannelData[ channelNum ].Freq = ( ( m_Reg40XX[ channelNum * 4 + 3 ] & 0x07 ) << 8 ) | m_Reg40XX[ channelNum * 4 + 2 ];

			// 再生周波数（PulseSkip）の再計算
			// 矩形波公式: F = CPU_CLOCK / (16 * (Freq + 1))
			// ここで正確に計算し直さないと、音程が変わった瞬間に古い周波数の「断片」が混ざる
		    if( m_ChannelData[ channelNum ].Freq >= 8 )
		    {
		        float freqHz = 1789772.5f / ( 16.0f * ( m_ChannelData[ channelNum ].Freq + 1 ) );
		        m_ChannelData[ channelNum ].PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
		    }
		    else
		    {
		        m_ChannelData[ channelNum ].PulseSkip = 0;
		    }

		    // 長さカウンタのリロード (ここが 0 だと音が出ない)
			// 上位5bitを使用してテーブルからカウント値を取得
			// 悪魔城伝説のような高速な曲では、ここでのリロードが発音時間を決定します。
			m_ChannelData[ channelNum ].KeyOffCounter = T_KEYOFF_COUNTER[ m_Reg40XX[ channelNum * 4 + 3 ] >> 3 ];

			// エンベロープリセット
			// キーオンの瞬間、ハードウェアエンベロープを最大音量(15)に戻します。
			m_ChannelData[ channelNum ].EnvelopeVolume = 0x0F;

			// 発音フラグ
			m_ChannelData[ channelNum ].KeyOn = true;

			// 位相リセット
		    m_ChannelData[ channelNum ].PulseIndex = 0; 
		}

		//==========================================================================
		//	@brief	ハードウェアカウンタ（フレームシーケンサ）
		//
		//	・ハードウェアエンベロープ制御
		//		FC音源の矩形波・ノイズチャンネルでは、音量をハードウェアで減衰させることが出来る。
		//		ただし初期ボリュームは最大固定であり、増幅させることは出来ない。
		//
		//	・更新タイミング
		//		カウンタのベースは240Hz。それぞれのカウンタは、以下の表のタイミングで
		//		更新される。
		//		・0（4ステップ）：240Hz（NTSC 約7457サイクル）周期
		//		・1（5ステップ）：192Hz（NTSC 約9321サイクル）周期
		//
		//		エンベロープ（E）、スイープ（S）、キーオフ（K）、線形（L）
		//		|4017H 7bit|   0|   1|   2|   3|   4|   5|   6|   7|   8|   9|  10|
		//		|         0|(休)|   E| ESK|   E| ESK|   E| ESK|   E| ESK|   E| ESK|
		//		|         1|   E| ESK|   E| ESK|(休)|   E| ESK|   E| ESK|(休)|   E|
		//
		//
		//	・エンベロープの特性
		//		初期ボリュームは15固定。x/240秒（x=1～16）ごとに1ずつ減算される。
		//		最短設定では約0.0625秒で消音に達する。
		//
		//	・$4017 書き込みによるカウンタベースタイマのリセット
		//		$4017への書き込みが発生すると、内部のフレームカウンタは即座にリセットされ、ステップ0から開始される。
		//
		//	・VBlankとの同期と5ステップモードの特性
		//		$4017のbit7を1（5ステップモード）に設定した場合、全ステップ（1/48秒相当）のサイクルが完了した後、次の書き込みがあるまでタイマーが一時停止（休止）する状態が発生する。
		//		この「休止期間」中にVBlank割り込み等に合わせて再度 $4017 へ書き込みを行うことで、プログラム側からAPUのタイマーをVBlank周期（1/60秒）へ強制的に同期させることが可能となる。
		//
		//	・効果音制作における有効性
		//		スイープ（音程変化）を多用する効果音（ドンキーコングJr.のジャンプ音や落下音等）では、この手動同期を行わないと、音程の変化速度と画面の動きが微妙にズレる現象が発生する。
		//		出典: http://dic.nicovideo.jp/a/fc音源
		//
		//	・エンベロープ（音量減衰）の定量的仕様
		//		NESのハードウェアエンベロープは、初期ボリュームが15（最大）に固定
		//		されており、x/240秒（x=1～16）ごとに1ずつ減衰する。
		//		最短設定（x=1）の場合、1/240秒ごとに音量が下がり、約0.0625秒で
		//		完全に消音（音量0）に達する。
		//		この「x」の値は $4000 / $4004 の下位4bit（レート）によって決定される。
		//==========================================================================
		public void CounterFunc()
		{
			// ステップを進める (0～3 または 0～4)
			m_FrameCounter++;

			// 4ステップモードと5ステップモードの最大値判定
			int maxStep = ( m_CntRate == 5 ) ? 5 : 4;
			if( m_FrameCounter >= maxStep )
			{
				m_FrameCounter = 0;
			}

			// エンベロープ（音量減衰）の更新サイクル
			// 矩形波とノイズの音量を 1 段階下げる処理
			EnvelopeCounterFunc();

			// 線形カウンタ（三角波専用タイマー）の更新サイクル
			// 三角波の極めて短い音長を制御する処理
			LinearCounterFunc();

			// 特定のステップ（偶数ステップ付近）でのみ スイープ(S) と 長さ(K) を更新
			if( m_FrameCounter % 2 == 0 )
			{
				// スイープ（周波数スライド）の更新サイクル
				// 矩形波の周波数を段階的に変化させる処理
				SweepCounterFunc();

				// 長さカウンタ（キーオフ）の更新サイクル
				// 指定時間が経過したチャンネルを消音する処理
				KeyOffCounterFunc();
			}
		}



		//==========================================================================
		//	@brief	その他のカウンタ演算 (ノイス・DPCM 等)
		//
		//	・役割
		//		主に DPCM（デルタ変調）チャンネルの再生状態を監視し、再生バッファが
		//		空になった際の挙動（停止、ループ、または IRQ 発生）を制御する。
		//
		//	・更新タイミング
		//		フレームシーケンサ（240Hz/192Hz）のタイミングに同期して実行される。
		//
		//	・DPCM の再生終了処理
		//		現在の再生残りサイズ（cd.DPCMLength）が 0 に達した際、
		//		$4010 の bit6（ループフラグ）が 0 であれば再生を停止し、
		//		bit7（IRQ 有効フラグ）が 1 であれば CPU に対して割り込みを要求する。
		//==========================================================================
		public void OtherCounterFunc( float elapsedCycle )
		{
/*			// DPCM チャンネル (channelNum=4) の参照
			ChannelData cd = m_ChannelData[ 4 ];

			// DPCM が有効（KeyOn）かつ、再生中である場合の判定
			if( cd.KeyOn )
			{
				// 再生残りバイト数が 0 に達したかを確認
				if( cd.DPCMLength <= 0 )
				{
					// $4010 bit6: ループ設定の確認
					if( ( m_Reg40XX[ 0x10 ] & 0x40 ) != 0 )
					{
						// ループ有効：アドレスと長さを初期値にリロードして再生を継続
						cd.DPCMAddr = cd.DPCMAddrStart;
						cd.DPCMLength = cd.DPCMLengthStart;
					}
					else
					{
						// ループ無効：再生を停止（KeyOn を下ろす）
						cd.KeyOn = false;

						// $4010 bit7: IRQ 有効設定の確認
						if( ( m_Reg40XX[ 0x10 ] & 0x80 ) != 0 )
						{
							// CPU に対して DPCM 割り込みを要求
							m_CPU.IrqReq = true;
						}
					}
				}
			}
*/
			// 三角波の線形カウンタ（LinearCounter）の 0 判定による消音補助など、
			// 240Hz タイミングで監視が必要な DPCM 以外の処理もここに記述可能。
		}
/*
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
*/


		//==========================================================================
		//	@brief	長さカウンタ（キーオフ）演算
		//
		//	・音長制御の概要
		//		各チャンネルの「音符の長さ」を管理する。フレームシーケンサ（240Hz）のタイミングに同期して実行され、指定されたカウントが 0 に達した瞬間に該当チャンネルの音を停止（消音）させる。
		//
		//	・長さの決定（ルックアップテーブル）
		//		$4003 / $4007 / $400B / $400F の上位 5bit（C）によって決定される。
		//		この値は直接の時間ではなく、T_KEYOFF_COUNTER テーブルを参照してカウント値へと変換される。
		//
		//	・停止フラグ（bit5）の影響
		//		$4000 等の bit5（KeyOffEnable）が 1 の場合、長さカウンタの減算は停止（ホールド）される。
		//		これはエンベロープのループ設定と共通のフラグであり、永続的に鳴らし続ける音（BGMのベース等）に使用される。
		//
		//	・リロードタイミング
		//		$4003 等への書き込みが発生した瞬間に、テーブルから新しいカウント値が読み込まれ、リロードされる。
		//==========================================================================
		private void KeyOffCounterFunc()
		{
			// 矩形波1, 2、三角波、ノイズが対象
			for( int channelNum = 0 ; channelNum < 4 ; channelNum++ )
			{
				ChannelData cd = m_ChannelData[ channelNum ];

				// 長さカウンタが無効（bit5=1）の場合は減算処理を行わない
				if( !cd.KeyOffEnable )
					continue;

				// カウンタが残っている場合は 1 段階ずつ減らす
				if( cd.KeyOffCounter > 0 )
				{
					cd.KeyOffCounter -= 1;

					// 0 に達した瞬間に発音フラグを下ろして消音する
					if( cd.KeyOffCounter <= 0 )
					{
						cd.KeyOn = false;
					}
				}
			}
		}



		//==========================================================================
		//	@brief	エンベロープカウンター演算
		//
		//	・減衰ロジックの概要
		//		矩形波1、2、およびノイズチャンネルの音量を時間経過とともに自動的に減少させる。
		//		減衰の更新サイクルはフレームシーケンサ（240Hzタイマー）のタイミングに同期して実行される。
		//
		//	・レートと周期の決定
		//		$4000 / $4004 / $400C の下位4bit（V）を「n」としたとき、n + 1 回のタイマー割り込みごとに音量が 1 段階下がる。
		//		n=0 が最短（最速の減衰）、n=15 が最長（最遅の減衰）となる。
		//
		//	・ループと長さカウンタの排他制御
		//		レジスタ bit5 が 1 の時、エンベロープはループモードとなり、音量が 0 に達した後に再び 15（最大）へリロードされる。
		//		この設定時、長さカウンタ（KeyOffCounter）による自動消音は無効化される。
		//
		//	・リセットタイミング
		//		本メソッド内では音量のリセット（15への復帰）は行わない。
		//		リセットは $4003 / $4007 / $400F への書き込み（キーオン）が発生した瞬間にのみ実行される。
		//==========================================================================
		private void EnvelopeCounterFunc()
		{
			// 矩形波1, 2, およびノイズが対象
			int[] targets = { 0, 1, 3 };

			foreach( int channelNum in targets )
			{
				ChannelData cd = m_ChannelData[ channelNum ];

				// 固定音量モード（bit4=1）の場合は減衰処理をスキップ
				if( !cd.EnvelopeEnable )
					continue;

				// 内部ディレイカウンタを更新
				cd.EnvelopeCounter -= 1;

				if( cd.EnvelopeCounter <= 0 )
				{
					// レジスタ下位4bit (n) + 1 を次回の周期としてリロード
					cd.EnvelopeCounter = (int)( m_Reg40XX[ channelNum * 4 ] & 0x0F ) + 1;

					if( cd.EnvelopeVolume > 0 )
					{
						// 音量を 1 段階下げる
						cd.EnvelopeVolume -= 1;
					}
					else
					{
						// 音量が 0 かつループ設定（bit5=1）なら最大値へリロード
						if( cd.EnvelopeLoop )
						{
							cd.EnvelopeVolume = 15;
						}
					}
				}
			}
		}


		//==========================================================================
		//	@brief	線形カウンタ（リニアカウンタ）演算
		//
		//	・三角波独自の消音制御
		//		三角波チャンネルのみに搭載されている、高精度な消音タイマー。
		//		長さカウンタ（KeyOffCounter）よりも細かい単位で音の停止を制御できる。
		//
		//	・更新タイミング
		//		フレームシーケンサ（240Hz）のタイミングに同期して実行される。
		//
		//	・リロードフラグの挙動
		//		$4008 の bit7（コントロールフラグ）が書き換えられた際、内部のリロード
		//		フラグがセットされ、次のタイマー周期でカウンタ値が再読み込みされる。
		//==========================================================================
		private void LinearCounterFunc()
		{
			// 三角波(channelNum=2)が対象
			ChannelData cd = m_ChannelData[ 2 ];

			// リロードフラグがセットされている場合
			if( cd.LinearReloadFlag )
			{
				// $4008 の下位 7bit から値をリロードする
				cd.LinearCounter = m_Reg40XX[ 8 ] & 0x7F;
			}
			else if( cd.LinearCounter > 0 )
			{
				// カウンタが残っていれば 1 段階ずつ減らす
				cd.LinearCounter -= 1;
			}

			// $4008 の bit7（コントロールフラグ）が 0 の場合のみ、リロードフラグをクリアする
			// 1の間はリロードされ続ける（＝減算が始まらない）ため、鳴りっぱなしになる
			if( ( m_Reg40XX[ 8 ] & 0x80 ) == 0 )
			{
				cd.LinearReloadFlag = false;
			}
		}



		//==========================================================================
		//	@brief	スイープカウンター演算
		//
		//	・スイープ機能の概要
		//		矩形波チャンネルの周波数を時間経過とともに自動的にスライド（スイープ）させる機能。
		//
		//	・更新タイミング
		//		フレームシーケンサ（240Hz）のタイミングに同期して実行される。
		//		$4001 / $4005 の bit7（有効フラグ）が 1 の場合に動作する。
		//
		//	・スイープの仕組み
		//		現在の周波数を右シフトした値を、元の周波数に加算（または減算）することで新しい周波数を算出する。
		//		シフト量（S）が 0 の場合は変化しない。
		//
		//	・消音（ミュート）条件
		//		計算後の周波数が $7FF（2047）を超えるか、元の周波数が 8 未満の場合、そのチャンネルは強制的に消音される。
		//==========================================================================
		private void SweepCounterFunc()
		{
			// スイープは矩形波1, 2（0, 1ch）のみが対象
			for( int channelNum = 0 ; channelNum < 2 ; channelNum++ )
			{
				ChannelData cd = m_ChannelData[ channelNum ];

				// まず現在の周波数で下限チェック ($008未満は無音)
				// 高音側の限界。これ未満は実機ではパルス波として成立しないため消音される
				if( cd.Freq < 8 )
				{
					cd.PulseSkip = 0;
					// スイープ有効無効に関わらず、このチャンネルは鳴らさない
					continue;
				}

				// $4001 / $4005 レジスタを参照し、スイープ有効フラグ(bit7)を確認
				byte regValue = m_Reg40XX[ channelNum * 4 + 1 ];
				if( ( regValue & 0x80 ) == 0 )
					continue;

				// 内部のスイープ用ディレイカウンタを更新
				cd.SweepCounter -= 1;

				if( cd.SweepCounter <= 0 )
				{
					// bit4-6: リフレッシュレート（更新速度）をリロード
					cd.SweepCounter = ( ( regValue >> 4 ) & 0x07 ) + 1;

					// bit0-2: シフト量
					int shift = regValue & 0x07;
					if( shift > 0 )
					{
						int delta = cd.Freq >> shift;

						// bit3: 減少(1)か増加(0)か
						if( ( regValue & 0x08 ) != 0 )
						{
							// 減少（高音へシフト）
							if( channelNum == 0 )
							{
								cd.Freq -= ( delta + 1 );
							}
							else
							{
								cd.Freq -= delta;
							}
							
							if( cd.Freq < 0 ) cd.Freq = 0;
						}
						else
						{
							// 増加（低音へシフト）
							cd.Freq += delta;
						}

						// 周波数更新に伴い、再生用の PulseSkip を再計算
						// 上限チェック ($7FF = 2047) もここで行う
						if( cd.Freq >= 8 && cd.Freq <= 0x7FF )
						{
							float freqHz = 1789772.5f / ( 16.0f * ( cd.Freq + 1 ) );
							cd.PulseSkip = ( 32.0f * freqHz ) / NesAPU.SAMPLING_RATE;
						}
						else
						{
							// 限界突破時は消音
							cd.PulseSkip = 0;
							cd.KeyOn = false;
						}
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
				sample = ( T_SQUARE_WAVE[channelData.Pulse, index] - 0.5f ) * vol;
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
			ChannelData channelData = m_ChannelData[ (int)WaveType.TRIANGLE ];

			// $4015 でチャンネル自体が OFF にされたなら、完全に 0 を返す（直流成分を消す）
			if( !channelData.KeyOn )
			{
				channelData.TriangleFadeVol = 0.0f;
				return 0.0f;
			}

			// 消音条件（カウンタ終了、または周波数が低すぎる）
			bool isStopping = ( channelData.LinearCounter == 0 ) || ( channelData.KeyOffCounter == 0 ) || ( channelData.Freq < 2 );

			if( isStopping )
				channelData.TriangleFadeVol = Math.Max( 0.0f , channelData.TriangleFadeVol - 0.01f );
			else
				channelData.TriangleFadeVol = Math.Min( 1.0f , channelData.TriangleFadeVol + 0.01f );

			// フェードが完全に 0 なら、計算せずに抜ける
			if( channelData.TriangleFadeVol <= 0.0f )
				return 0.0f;

			int index = ( int )( channelData.PulseIndex ) & 0x1f;

			// センター寄せした波形値
			float sample = ( T_SQUARE_WAVE[ 4 , index ] - 0.5f ) * channelData.Volume;

			// 音が鳴っている間だけ位相を進める
			if( !isStopping )
			{
				channelData.PulseIndex += channelData.PulseSkip;
				if( channelData.PulseIndex >= 32.0f )
					channelData.PulseIndex -= 32.0f;
			}
			return sample;
		}



		//==========================================================================
		//	@brief	ノイズチャンネルの波形生成
		//
		//	・ノイズ生成の仕組み
		//		15bitのシフトレジスタ（LFSR）を使用し、特定のビット同士を XOR した値を最上位ビットにフィードバックすることで擬似乱数を生成する。
		//
		//	・短周期モード（金属音）
		//		$400E の bit7 が 1 の時、フィードバックに使用するビット位置が変更され、乱数の周期が 32,767 から 93（または31等）へと劇的に短くなる。
		//		これにより、音色に規則的な倍音が混ざり、金属的な質感に変化する。
		//
		//	・消音条件
		//		長さカウンタ（KeyOffCounter）が 0 の時、または $400E の周波数が 0 （極めて高音）でサンプリングに追いつかない場合は消音する。
		//
		//	・周波数（カウンタ）の演算
		//		$400E で設定された周期（Freq）に基づき、1サンプル（1/48000秒）あたりに進むべき位相量（PulseSkip）を算出し、PulseIndex に加算していく。
		//
		//	・演算の仕組み
		//		PulseIndex が 1.0f を超えるごとに、実機のノイズカウンタが 1 周期完了したとみなし、シフトレジスタ（ShiftReg）の更新を実行する。
		//		高音設定（Freq が小さい）ほど PulseSkip が大きくなり、1サンプル内で	複数回のシフトが発生することで、砂嵐のような高域ノイズが生成される。
		//==========================================================================
		public float RenderWaveNOISE()
		{
			ChannelData channelData = m_ChannelData[ 3 ];

			// 発音フラグまたは長さカウンタによる消音チェック
			if( !channelData.KeyOn || channelData.KeyOffCounter <= 0 )
				return 0.0f;

			// ボリュームの決定
			float volume = channelData.EnvelopeEnable ? ( float )channelData.EnvelopeVolume / 15.0f : channelData.Volume;

			// ---------------------------------------------------------
			// ノイズカウンターの演算（位相更新）
			// ---------------------------------------------------------
			// PulseSkip = ( CPU_CLOCK / cd.Freq ) / SAMPLING_RATE
			channelData.PulseIndex += channelData.PulseSkip;

			// 1サンプルの間にカウンタ周期が何回巡ったかを while で処理
			// これにより、48kHzを超える高域ノイズも正しくサンプリングされる
			while( channelData.PulseIndex >= 1.0f )
			{
				// シフトレジスタ（LFSR）の更新
				int tap = ( channelData.Ch4Type ) ? 6 : 1;
				int feedback = ( ( channelData.Ch4ShiftReg >> 0 ) ^ ( channelData.Ch4ShiftReg >> tap ) ) & 0x01;

				// 15bit幅でシフト（実機通り bit0 と bit1 または bit6 を XOR して bit14 へ）
				channelData.Ch4ShiftReg = (ushort)( ( channelData.Ch4ShiftReg >> 1 ) | ( feedback << 14 ) );

				channelData.PulseIndex -= 1.0f;
			}

			// 出力レベルの決定（実機は bit0 が 0 なら音あり、1 なら無音）
			return ( ( channelData.Ch4ShiftReg & 0x01 ) == 0 ) ? volume : -volume;
		}



		//==========================================================================
		//	@brief	DPCM チャンネルの波形生成
		//
		//	・DPCM の仕組み
		//		メモリから読み込んだ 1 ビットデータが 1 なら DPCMVolume を +2、
		//		0 なら -2 する（0-127 の範囲内）。この「差分」の積み重ねが音になる。
		//
		//	・再生速度の制御
		//		$4010 で設定された周波数（T_DPCM_FREQ）に基づき、PulseSkip 分だけ
		//		1サンプル内でのビット更新（ステップ）を進める。
		//==========================================================================
		public float RenderDPCM()
		{
			ChannelData cd = m_ChannelData[ 4 ];

			// 再生中でない、またはデータが空なら現在の電圧を維持して出力
			if( !cd.KeyOn || cd.DPCMLength <= 0 )
			{
				return ( float )cd.DPCMVolume / 127.0f;
			}

			// 再生速度に合わせてビットを回す
			cd.PulseIndex += cd.PulseSkip;

			while( cd.PulseIndex >= 1.0f )
			{
				// 現在のビット（DPCMReadBit 番目）を確認して電圧を増減
				if( ( cd.DPCMSample & cd.DPCMReadBit ) != 0 )
				{
					if( cd.DPCMVolume <= 125 ) cd.DPCMVolume += 2;
				}
				else
				{
					if( cd.DPCMVolume >= 2 ) cd.DPCMVolume -= 2;
				}

				// 次のビットへ
				cd.DPCMReadBit <<= 1;

				// 8ビット（1バイト）分を使い切った場合
				if( cd.DPCMReadBit == 0 )
				{
					cd.DPCMReadBit = 0x01;
					
					// 次の 1 バイトをフェッチ
					if( cd.DPCMLength > 0 )
					{
						cd.DPCMLength -= 1;
						
						// アドレスをインクリメント（$FFFF の次は $8000 に戻る実機仕様）
						cd.DPCMAddr = ( ushort )( ( cd.DPCMAddr == 0xFFFF ) ? 0x8000 : cd.DPCMAddr + 1 );
						cd.DPCMSample = m_NES.m_CPU.Read08( cd.DPCMAddr );
					}

					// 再生終了判定（OtherCounterFunc でも監視しているが、ここでも即時停止を行う）
					if( cd.DPCMLength <= 0 )
					{
						if( cd.DPCMLoopEnable )
						{
							cd.DPCMAddr = cd.DPCMRegAddr;
							cd.DPCMLength = cd.DPCMRegLength;
						}
						else
						{
							cd.KeyOn = false;
							break;
						}
					}
				}

				cd.PulseIndex -= 1.0f;
			}

			// DPCM は 0-127 の範囲なので、0.0-1.0f に正規化して返す
			return ( float )( cd.DPCMVolume - 64 ) / 127.0f;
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
		// フレーム跨ぎ（サイクルリセット）の検知
		// Cycles が前回値より小さければ、新フレーム開始と判断して内部時計をリセットする。
		if( Cycles < m_nLastUpdateCycle ) 
		{
			m_nLastUpdateCycle = 0;
			m_LastSyncCycle = 0; 
			m_NextSampleTargetCycle = 0;
			m_FrameSeqAccumulator = 0;
		}

		// レジスタが書き換わる「直前」までの音を、現在のパラメータで生成しておく。
		// これにより、サンプル単位での正確なパラメータ変更が反映される。
		SyncAudio( ( long )Cycles );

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
	//	@brief	オーディオ同期と波形生成
	//
	//	・サンプリング同期
	//		CPUクロック（1789772.5Hz）とサンプリングレート（48000Hz）の比率に基づき、1サンプル生成に必要なCPUサイクル数を算出する。
	//		経過サイクルがこの閾値に達するごとに波形レンダリングを行い、オーディオバッファへ格納する。
	//
	//	・フレームシーケンサ（タイマー）との二重ループ構造
	//		APU内部の音量減衰（エンベロープ）や音長停止（長さカウンタ）は、サンプル	周期よりも遥かに遅い240Hz（または192Hz）のタイマーで駆動される。
	//		本メソッドでは、サンプル生成のループ処理の「途中」であっても、タイマー更新時刻（約7457サイクル周期）に到達した瞬間に CounterFunc を実行する仕組みをとる。
	//		これにより、サンプル単位で正確な音量変化を実現する。
	//
	//	・即時同期の仕組み
	//		CPUがAPUレジスタを書き換える直前までのサイクル分を、本メソッドで「先行して」レンダリングする。
	//		書き換え前の音色・音程でバッファを埋めた直後にレジスタを更新することで、時間軸上の矛盾を解消し、高速な音程変化時における波形の連続性を担保する。
	//==========================================================================
	private float m_prevInput = 0;
    private float m_prevOutput = 0;

private float m_DebugTimer = 0;
	private int m_SampleCountIdx = 0;

	public void SyncAudio( long cpuCycle )
	{
if( m_CPU == null || m_RegData == null )
			return;

		// 1. 初回同期
		if( m_LastSyncCycle == 0 )
		{
			m_LastSyncCycle = cpuCycle;
			return;
		}

		// 2. 経過サイクルの算出
		long delta = cpuCycle - m_LastSyncCycle;

		// 巻き戻りや異常な遅延（1フレーム以上）は強制リセットして速度を維持
		if( delta < 0 || delta > 100000 )
		{
			m_LastSyncCycle = cpuCycle;
			return;
		}

		// 3. フレームシーケンサ (240Hz) の同期
		m_FrameSeqAccumulator += ( double )delta;
		const double cyclesPer240Hz = 1789772.5 / 240.0;
		while( m_FrameSeqAccumulator >= cyclesPer240Hz )
		{
			m_RegData.CounterFunc();
			m_FrameSeqAccumulator -= cyclesPer240Hz;
		}

		// 4. サンプル生成 (48kHz) の同期
		// ここで cyclesPerSample を 37.286... という固定値で回すのが「動いていた時」の仕様です
		m_NextSampleTargetCycle += ( double )delta;
		const double cyclesPerSample = 1789772.5 / 48000.0;

		// 溜まっているサイクルがある限り、サンプルを生成しきる（これがスロー防止の鍵）
		int safetyCounter = 0;
		while( m_NextSampleTargetCycle >= cyclesPerSample && safetyCounter < 2000 )
				{
			// 各チャンネルの出力を初期化
			float s0 = 0, s1 = 0, s2 = 0, s3 = 0, s4 = 0;

			// KeyOn かつ 長さカウンタがある場合のみレンダリングを実行
			// これにより、デモ中の「完全な無音」では 0 以外が混ざらなくなる
			if( m_RegData.m_ChannelData[0].KeyOn ) s0 = m_RegData.RenderWaveSQUARE( 0 );
			if( m_RegData.m_ChannelData[1].KeyOn ) s1 = m_RegData.RenderWaveSQUARE( 1 );
			if( m_RegData.m_ChannelData[2].KeyOn ) s2 = m_RegData.RenderWaveTRIANGRE();
			if( m_RegData.m_ChannelData[3].KeyOn ) s3 = m_RegData.RenderWaveNOISE();
			if( m_RegData.m_ChannelData[4].KeyOn ) s4 = m_RegData.RenderDPCM();

/*
			s0 = m_RegData.RenderWaveSQUARE( 0 );
			s1 = m_RegData.RenderWaveSQUARE( 1 );
			s2 = m_RegData.RenderWaveTRIANGRE();
			s3 = m_RegData.RenderWaveNOISE();
			s4 = m_RegData.RenderDPCM();
*/
			// 拡張音源のレンダリング
			float s_ext = 0.0f;
			if( m_NES.m_Mapper != null )
			{
				s_ext = m_NES.m_Mapper.SoundFunc((float)cpuCycle);
			}

			// 合成してバッファへ（音量 0.15f で調整）
			float mixed = ( ( s0 * 0.5f ) + ( s1 * 0.5f ) + ( s2 * 1.0f ) + ( s3 * 0.15f ) + ( s4 * 1.5f ) + ( s_ext * 1.0f ) ) * 0.15f;

			// ハイパスフィルタ (DCカット) ---
			float output = mixed - m_prevInput + (m_prevOutput * 0.999f);
			m_prevInput = mixed;
			m_prevOutput = output;

			m_AudioOutBuffer.Enqueue( output );
			m_AudioOutBuffer.Enqueue( output );

			m_NextSampleTargetCycle -= cyclesPerSample;
			safetyCounter++;
		}
		m_LastSyncCycle = cpuCycle;
	}
	public void ResetFrameSync()
	{
		m_LastSyncCycle = 0;
		m_NextSampleTargetCycle = 0;
		m_FrameSeqAccumulator = 0;
	}

}
