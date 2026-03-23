//==========================================================================
// Konami VRC6 
// 悪魔城伝説 
//==========================================================================
using UnityEngine;
using System;
using System.Collections.Generic;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper24 : NesMapper
{
	private	int			nPage;
	private	byte[]		VBank = new byte[ 16 ];

	private	byte		IRQ_Enable = 0;
	private	byte		IRQ_Cnt = 0;
	private	byte		IRQ_Latch;
	private	int			IRQ_Clock;

	// 各チャンネルのデータ 
	private	List<NesAPU.ChannelData>		m_ChannelData = new List<NesAPU.ChannelData>();

	// イベントキュー 
	private 	List<NesAPU.EventQue>		m_EventQue = new List<NesAPU.EventQue>();

	// 各レジスタ値 
	private 	byte[]						m_Reg40XX = new byte[ 12 ];

	// 排他処理用 
	private	object							m_Lock = new object();

	private static float[,] T_SQUARE_WAVE =
	{
		// 矩形波 DUTY比 6.25% 
		{
			1.0f, 1.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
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
		// 矩形波 DUTY比 18.75% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 0.0f, 0.0f,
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
		// 矩形波 DUTY比 31.25% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 37.5% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 43.75% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
			0.0f, 0.0f, 0.0f, 0.0f,
		},
		// 矩形波 DUTY比 50.0% 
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
		// 矩形波 DUTY比 100% 
		{
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
			1.0f, 1.0f, 1.0f, 1.0f,
		},

		// 鋸波テーブル 
		{
			(float)(255.0f / 31.0f *  0)/255.0f, (float)(255.0f / 31.0f *  0)/255.0f, (float)(255.0f / 31.0f *  2)/255.0f, (float)(255.0f / 31.0f *  2)/255.0f,
			(float)(255.0f / 31.0f *  4)/255.0f, (float)(255.0f / 31.0f *  4)/255.0f, (float)(255.0f / 31.0f *  6)/255.0f, (float)(255.0f / 31.0f *  6)/255.0f,
			(float)(255.0f / 31.0f *  8)/255.0f, (float)(255.0f / 31.0f *  8)/255.0f, (float)(255.0f / 31.0f * 10)/255.0f, (float)(255.0f / 31.0f * 10)/255.0f,
			(float)(255.0f / 31.0f * 12)/255.0f, (float)(255.0f / 31.0f * 12)/255.0f, (float)(255.0f / 31.0f * 14)/255.0f, (float)(255.0f / 31.0f * 14)/255.0f,
			(float)(255.0f / 31.0f * 16)/255.0f, (float)(255.0f / 31.0f * 16)/255.0f, (float)(255.0f / 31.0f * 18)/255.0f, (float)(255.0f / 31.0f * 18)/255.0f,
			(float)(255.0f / 31.0f * 20)/255.0f, (float)(255.0f / 31.0f * 20)/255.0f, (float)(255.0f / 31.0f * 22)/255.0f, (float)(255.0f / 31.0f * 22)/255.0f,
			(float)(255.0f / 31.0f * 24)/255.0f, (float)(255.0f / 31.0f * 24)/255.0f, (float)(255.0f / 31.0f * 26)/255.0f, (float)(255.0f / 31.0f * 26)/255.0f,
			(float)(255.0f / 31.0f * 28)/255.0f, (float)(255.0f / 31.0f * 28)/255.0f, (float)(255.0f / 31.0f * 30)/255.0f, (float)(255.0f / 31.0f * 30)/255.0f,
		},
	};

	//================================================
	//	@brief	レジスタに書く 
	//================================================
	public void Write( ushort Reg , byte value )
	{
		if( Reg == 0x9003 )
		{
			m_Reg40XX[ 3 ] = value;
			return;
		}
		if( Reg == 0x00FF )
		{
			return;
		}

		byte reg = (byte)( Reg & 0x03 );
		int		channelNum = ( ( Reg >> 12 ) & 0x3 ) - 1;

		if (channelNum < 0 || channelNum > 2) return;

		m_Reg40XX[ channelNum * 4 + reg ] = value;

		switch( reg )
		{
			//==========================================================================
			// MDDDVVVV 矩形波１ 制御レジスタ（音色・音量） 
			// V：ボリューム 
			// D：Duty Cycle
			// M：Mode (1: ignore duty) 
			// D： Duty比 00：6.25%　01 : 12.5%　02：18.75%　03：25%　04：31.25%　05：37.5%　06：43.75%　07：50.25%　M：100%
			//==========================================================================
			case 0x0000:
			{
				if (channelNum == 2)
				{
					// 鋸波ボリューム ($B000)
					m_ChannelData[2].Volume = (float)(value & 0x3F) / 63.0f;
					m_ChannelData[2].Pulse = 9;
				}
				else
				{
					// 矩形波ボリューム ($9000, $A000)
					m_ChannelData[channelNum].Volume = (float)(value & 0x0F) / 15.0f;
					if ((value & 0x80) == 0)
						m_ChannelData[channelNum].Pulse = (value & 0x70) >> 4;
					else
						m_ChannelData[channelNum].Pulse = 8;
				}
			}
			break;


			//==========================================================================
			// FFFFFFFF 矩形波１ 制御レジスタ（周波数下位） 
			// F：周波数（0-7bit）
			// 　・値が小さいほど高音になる 
			//==========================================================================
			case 0x0001:	// 周波数下位
			case 0x0002:	// 周波数上位・有効フラグ
			{
int period = ((m_Reg40XX[channelNum * 4 + 2] & 0x0F) << 8) | m_Reg40XX[channelNum * 4 + 1];

            // シフト反映
            if ((m_Reg40XX[3] & 0x02) != 0) period >>= 4;
            else if ((m_Reg40XX[3] & 0x04) != 0) period >>= 8;

            m_ChannelData[channelNum].Freq = period;

            // --- 音階修正のポイント ---
            // 本体の矩形波 (APU) は CPU_CLOCK / (16 * (period + 1)) です。
            // あなたの T_SQUARE_WAVE は 32要素なので、1周期を32分割して進める必要があります。

            float freqHz = 0;
            if (channelNum == 2) {
                // 鋸波 (Sawtooth): 実機は 14クロックで1ステップ進む (1周期 = 14 * 7 = 98クロック)
                // ただし、テーブルが32要素なら、それに合わせた係数にする必要があります。
                // 1周期を 14 * (period + 1) と定義します。
                freqHz = (float)NesCPU.CPU_CLOCK / (14.0f * (period + 1));
            } else {
                // 矩形波 (Square): 1周期 = 16 * (period + 1)
                freqHz = (float)NesCPU.CPU_CLOCK / (16.0f * (period + 1));
            }

            // 1サンプルあたり、32要素のテーブルをどれだけ進むか (PulseSkip)
            // この 32.0f がテーブルサイズと一致していることが絶対条件です。
            m_ChannelData[channelNum].PulseSkip = (32.0f * freqHz) / NesAPU.SAMPLING_RATE;

            if (reg == 0x0002) {
                m_ChannelData[channelNum].KeyOn = ((value & 0x80) != 0);
                if (!m_ChannelData[channelNum].KeyOn) m_ChannelData[channelNum].PulseIndex = 0;
            }
			}
			break;
		}
	}



	//================================================
	//	@brief	経過時間からキューを取得する 
	//================================================
	public void GetEventQue(float Cycles)
	{
	    lock (m_Lock)
	    {
	        try
	        {
	            while (m_EventQue.Count > 0)
	            {
	                // 現在のサイクルが 0 に近い場合（新フレーム開始直後）、
	                // キューに古いフレームの大きな値が残っていたら、それを「古いイベント」として処理するか破棄する必要がある
	                if (Cycles < m_EventQue[0].Cycles)
	                {
	                    // もしサイクル差が1フレーム分以上あるなら、それは古いフレームの遺物なので実行してしまう
	                    if (m_EventQue[0].Cycles - Cycles > 30000) 
	                    {
	                         // 実行して削除
	                         Write(m_EventQue[0].Reg, m_EventQue[0].Value);
	                         m_EventQue.RemoveAt(0);
	                         continue;
	                    }
	                    break;
	                }

	                Write(m_EventQue[0].Reg, m_EventQue[0].Value);
	                m_EventQue.RemoveAt(0);
	            }
	        }
	        catch (System.Exception ex) { }
	    }
	}

	//================================================
	//	@brief	イベントキューにイベントを追加する 
	//	@param	実行サイクル数 
	//	@param	設定レジスタ 
	//	@param	設定値 
	//	@note	APUレジスタに何らかの変更が加えられた場合、このキューに追加していく 
	//================================================
	public void AddEvent( int Cycles , ushort Reg , byte Value )
	{
		// サウンドはスレッドで呼ばれているっぽいので排他処理を行う 
		lock( m_Lock )
		{
			// 演奏の為の値 
			m_EventQue.Add( new NesAPU.EventQue( (float)Cycles , Reg , Value ) );
		}
	}



	//================================================
	//	@brief	バンク初期化 
	//================================================
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		m_CPU.SetPrgBank( 0 , 1 , prg - 2 , prg - 1 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );

		/* Reset VBank Registers */
		for( nPage=0 ; nPage<16 ; nPage++ )
			VBank[ nPage ] = 0x00;


		for( int cnt=0 ; cnt<3 ; cnt++ )
			m_ChannelData.Add( new NesAPU.ChannelData( cnt ) );

		// イベントキュークリア 
		m_EventQue.Clear();
	}



	//================================================
	//	@brief	ROM領域アクセス 
	//	@param	アドレス 
	//	@param	値 
	//================================================
	public override void BankChange( ushort Addr , byte Value )
	{
		byte prg = (byte)( m_PrgRomBankCount * 2 );
		switch ( Addr )
		{
			case 0x8000:
			case 0x8001:
			case 0x8002:
			case 0x8003:
				m_CPU.SetPrgBank( 0 , (int)Value * 2 + 0 );
				m_CPU.SetPrgBank( 1 , (int)Value * 2 + 1 );
			break;

			case 0xb003:
				/* Name Table Mirroring */
				switch( ( Value & 0x0c ) >> 2 )
				{
					case 0x00:
						m_PPU.SetMirroring( 1 );   /* Vertical */
					break;
					case 0x01:
						m_PPU.SetMirroring( 0 );   /* Horizontal */
					break;
					case 0x02:
						m_PPU.SetMirroring( 3 );   /* One Screen 0x2000 */
					break;
					case 0x03:
						m_PPU.SetMirroring( 2 );   /* One Screen 0x2400 */
					break;
				}
			break;

			case 0xC000:
			case 0xC001:
			case 0xC002:
			case 0xC003:
				m_CPU.SetPrgBank( 2 , Value );
			break;

			case 0xD000:
				m_PPU.SetChrBank( 0 , Value );
			break;

			case 0xD001:
				m_PPU.SetChrBank( 1 , Value );
			break;

			case 0xD002:
				m_PPU.SetChrBank( 2 , Value );
			break;

			case 0xD003:
				m_PPU.SetChrBank( 3 , Value );
			break;

			case 0xE000:
				m_PPU.SetChrBank( 4 , Value );
			break;

			case 0xE001:
				m_PPU.SetChrBank( 5 , Value );
			break;

			case 0xE002:
				m_PPU.SetChrBank( 6 , Value );
			break;

			case 0xE003:
				m_PPU.SetChrBank( 7 , Value );
			break;

			//==========================================================================
			// LLLLLLLL IRQ Latch 
			// L： reload value for latch
			//==========================================================================
			case 0xF000:
				IRQ_Latch = (byte)Value;
			break;

			//==========================================================================
			// _____MEA IRQ Control 
			// M： mode (1=cycle, 0=scanline) 
			// E： enable IRQ 
			// A： acknowledge bit 
			//==========================================================================
			case 0xF001:
				IRQ_Enable = (byte)( Value & 0x03 );
				if( ( IRQ_Enable & 0x02 ) == 0x02 )
				{
					IRQ_Cnt = IRQ_Latch;
					IRQ_Clock = 0;
				}
			break;

			//==========================================================================
			// ________ IRQ Acknowledge 
			//==========================================================================
			case 0xF002:
				IRQ_Enable = (byte)( ( IRQ_Enable & 0x01 ) * 3 );
			break;

			//==========================================================================
			// 拡張音源 
			//==========================================================================
			case 0x9000:
			case 0xA000:
			case 0xB000:
			case 0x9001:
			case 0xA001:
			case 0xB001:
			case 0x9002:
			case 0xA002:
			case 0xB002:
				AddEvent( m_CPU.CPU_CYCLE , Addr , Value );
			break;
		}
	}



	//================================================
	//	@brief	拡張音源作成 
	//	@param	CPUサイクル 
	//	@return	拡張音源音声 
	//================================================
	public override float SoundFunc( float Cycle )
	{
		GetEventQue( Cycle );

		float s0 = RenderWaveSQUARE( 0 ); // 拡張矩形波1
		float s1 = RenderWaveSQUARE( 1 ); // 拡張矩形波2
		float s2 = RenderWaveSAW();	  // 鋸波

		// 鋸波(s2)を少し強めに混ぜ、全体を /3 ではなく固定値で割って音圧を稼ぐ
		// 鋸波（Saw）はレンジが広い（5bit）ため、矩形波（4bit）より少し音量を大きくしないと「あの重厚感」が出まおない
		return (s0 + s1 + s2 ) / 2.0f;
	}



	//================================================
	//	@brief	拡張音源の矩形波WAVEデータを作成します 
	//	@param	チャンネル番号 
	//	@return	値 
	//================================================
	public float RenderWaveSQUARE( int channelNum )
	{
		NesAPU.ChannelData cd = m_ChannelData[ channelNum ];
		if( !cd.KeyOn ) return 0;

		int index = (int)( cd.PulseIndex ) & 0x1f;
		float sample = T_SQUARE_WAVE[ cd.Pulse , index ] * cd.Volume;

		cd.PulseIndex += cd.PulseSkip;
		if( cd.PulseIndex >= 32.0f ) cd.PulseIndex -= 32.0f;

		return( sample );
	}



	//================================================
	//	@brief	拡張音源のノコギリ波WAVEデータを作成します 
	//	@return	値 
	//================================================
	public float RenderWaveSAW()
	{
NesAPU.ChannelData cd = m_ChannelData[2];
    if (!cd.KeyOn) return 0;

    int index = (int)(cd.PulseIndex) & 0x1F;
    
    // 鋸波テーブルから取得
    float sample = T_SQUARE_WAVE[9, index] * cd.Volume;

    // ★ 対策1: 鋸波を 2.0f 倍以上に増幅する
    // (矩形波は 0 or 1 ですが、鋸波は階段状なので平均エネルギーが低いため)
    sample *= 2.5f; 

    cd.PulseIndex += cd.PulseSkip;
    if (cd.PulseIndex >= 32.0f) cd.PulseIndex -= 32.0f;

    return sample;
	}



	//================================================
	//	@brief	VSync終了時にコールされる 
	//	@return	CPUサイクル値 
	//================================================
	public override void VSyncEnd(float Cycle)
	{
	    lock (m_Lock)
	    {
	        // 削除するのではなく、残っているイベントを現在のレジスタに最終反映させる
	        while (m_EventQue.Count > 0)
	        {
	            Write(m_EventQue[0].Reg, m_EventQue[0].Value);
	            m_EventQue.RemoveAt(0);
	        }
	    }
	}


	//================================================
	//	@brief	IRQカウンタ 
	//	@return	加算サイクル値 
	//================================================
	public override void Cycle( int Cycle )
	{
		if( ( IRQ_Enable & 0x02 ) == 0x02 )
		{
			IRQ_Clock += Cycle;
			while( IRQ_Clock >= 0x72 )
			{
				IRQ_Clock -= 0x72;
				if( IRQ_Cnt == 0xFF )
				{
					m_CPU.IrqReq = true;
					IRQ_Cnt = IRQ_Latch;
				}
				else
				{
					IRQ_Cnt += 1;
				}
			}
		}
	}
}

