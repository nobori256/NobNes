//==========================================================================
// Konami VRC2 
// ✕Akumajou Special: Boku Dracula-kun
//   悪魔城スペシャル　ぼくドラキュラくん
//   
// ○Contra
//   魂斗羅
//   
// ○Crisis Force
//   クライシスフォース
//   
// ○Dragon Scroll
//   ドラゴンスクロール
//   
// ○Ganbare Goemon 2
//   がんばれゴエモン２
//   
// ○Getsufuu Maden
//   月風魔伝
//   
// ○Jarinko Chie: Bakudan Musume no Shiawase Sagashi
//   じゃりン子チエ
//   
// ○Konami Wai Wai World
//   コナミ　ワイワイワールド
//   
// ○Parodius Da!
//   パロディウスだ！
//   
// ○Tiny Toon Adventures
//   タイニートゥーンアドベンチャーズ
//==========================================================================
using System;
using UnityEngine;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper23 : NesMapper
{
	private	int			nPage;

	private	byte		Bank_Selector;
	private	byte[]		reg = new byte[ 16 ];

	private	byte		IRQ_Enable = 0;
	private	byte		IRQ_Cnt = 0;
	private	byte		IRQ_Latch = 0;
	private	int			IRQ_Clock;



	//================================================
	//	@brief	バンク初期化 
	//================================================
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		m_CPU.SetPrgBank( 0 , 1 , prg - 2 , prg - 1 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );

		for( nPage=0 ; nPage<16 ; nPage++ )
			reg[ nPage ] = (byte)nPage;

		reg[ 8 ] = 0x00;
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
			case 0x8004:
			case 0x8008:
			case 0x800C:
			{
                    Value %= prg;
                    if ( reg[ 8 ] != 0 ) 
					m_CPU.SetPrgBank( 2 , Value );
				else
					m_CPU.SetPrgBank( 0 , Value );
			}
			break;

			case 0x9000:
				if( Value != 0xFF )
				{
					/* Name Table Mirroring */
					switch ( Value & 0x03 )
					{
						case 0:
							m_PPU.SetMirroring( 1 );	 /* Vertical */
						break;
						case 1:
							m_PPU.SetMirroring( 0 );	 /* Horizontal */
						break;
						case 2:
							m_PPU.SetMirroring( 3 );	 /* One Screen 0x2000 */
						break;
						case 3:
							m_PPU.SetMirroring( 2 );	 /* One Screen 0x2400 */
						break;
					}
				}
			break;

			case 0x9008:
				reg[ 8 ] = (byte)( Value & 0x02 );
			break;

			case 0xA000:
			case 0xA004:
			case 0xA008:
			case 0xA00C:
                Value %= prg;
                m_CPU.SetPrgBank( 1 , Value );
			break;

			case 0xB000:
				reg[ 0 ] = (byte)( ( reg[ 0 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 0 , reg[ 0 ] );
			break;

			case 0xB001:
			case 0xB004:
				reg[ 0 ] = (byte)( ( reg[ 0 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 0 , reg[ 0 ] );
			break;

			case 0xB002:
			case 0xB008:
				reg[ 1 ] = (byte)( ( reg[ 1 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 1 , reg[ 1 ] );
			break;

			case 0xB003:
			case 0xB00C:
				reg[ 1 ] = (byte)( ( reg[ 1 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 1 , reg[ 1 ] );
			break;

			case 0xC000:
				reg[ 2 ] = (byte)( ( reg[ 2 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 2 , reg[ 2 ] );
			break;

			case 0xC001:
			case 0xC004:
				reg[ 2 ] = (byte)( ( reg[ 2 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 2 , reg[ 2 ] );
			break;

			case 0xC002:
			case 0xC008:
				reg[ 3 ] = (byte)( ( reg[ 3 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 3 , reg[ 3 ] );
			break;

			case 0xC003:
			case 0xC00C:
				reg[ 3 ] = (byte)( ( reg[ 3 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 3 , reg[ 3 ] );
			break;

			case 0xD000:
				reg[ 4 ] = (byte)( ( reg[ 4 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 4 , reg[ 4 ] );
			break;

			case 0xD001:
			case 0xD004:
				reg[ 4 ] = (byte)( ( reg[ 4 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 4 , reg[ 4 ] );
			break;

			case 0xD002:
			case 0xD008:
				reg[ 5 ] = (byte)( ( reg[ 5 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 5 , reg[ 5 ] );
			break;

			case 0xD003:
			case 0xD00C:
				reg[ 5 ] = (byte)( ( reg[ 5 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 5 , reg[ 5 ] );
			break;

			case 0xE000:
				reg[ 6 ] = (byte)( ( reg[ 6 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 6 , reg[ 6 ] );
			break;

			case 0xE001:
			case 0xE004:
				reg[ 6 ] = (byte)( ( reg[ 6 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 6 , reg[ 6 ] );
			break;

			case 0xE002:
			case 0xE008:
				reg[ 7 ] = (byte)( ( reg[ 7 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank( 7 , reg[ 7 ] );
			break;

			case 0xE003:
			case 0xE00C:
				reg[ 7 ] = (byte)( ( reg[ 7 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank( 7 , reg[ 7 ] );
			break;

			case 0xF000:
				IRQ_Latch = (byte)( ( IRQ_Latch & 0xF0 ) | ( Value & 0x0F ) );
			break;

			case 0xF004:
				IRQ_Latch = (byte)( ( IRQ_Latch & 0x0F ) | ( ( Value & 0x0F ) << 4 ) );
			break;

			case 0xF008:
				IRQ_Enable = (byte)( Value & 0x03 );
                if((IRQ_Enable & 0x02 )== 1)
                    IRQ_Cnt = IRQ_Latch;
			break;

			case 0xF00C:
				IRQ_Enable = (byte)((IRQ_Enable & 0x01) * 3);
			break;
		}
	}



	//================================================
	//	@brief	IRQカウンタ 
	//	@return	加算サイクル値 
	//================================================
	public override void Cycle( int Cycle )
	{
        if ((IRQ_Enable & 0x02) == 0x02)
        {
            IRQ_Clock += Cycle;
            while (IRQ_Clock >= 0x72)
            {
                IRQ_Clock -= 0x72;
                if (IRQ_Cnt == 0xFF)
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
