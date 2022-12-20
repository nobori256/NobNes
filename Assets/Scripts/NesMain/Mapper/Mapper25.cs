//==========================================================================
// Konami VRC4 
// ○Bio Miracle Bokutte Upa
//   バイオミラクル　ぼくってウパ
//   
// ○Ganbare Goemon Gaiden
//   がんばれゴエモン外伝
//   
// ○Gradius II
//   グラディウスII
//   
// ○Racer Mini Yonku
//   レーサーミニ四駆
//   
// ✕Teenage Mutant Ninja Turtles
//   ティーンエージ　ミュータント・ニンジャ・タートルズ
//   
// ✕Teenage Mutant Ninja Turtles 2
//   ティーンエージ　ミュータント・ニンジャ・タートルズ２
//==========================================================================
using System;
using UnityEngine;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper25 : NesMapper
{
	private	int			nPage;

	private	byte		Bank_Selector;
	private	byte[]		VBank = new byte[ 16 ];

	private	byte		IRQ_Enable = 0;
	private	byte		IRQ_Cnt = 0;
	private	byte		IRQ_Latch;
	private	int			IRQ_Clock;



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
            case 0x8002:
            case 0x8004:
            case 0x8006:
			{
				/* Set ROM Banks */
				Value %= prg;
				if ( Bank_Selector != 0 ) 
					m_CPU.SetPrgBank( 2 , Value );
				else
					m_CPU.SetPrgBank( 0 , Value );
			}
			break;

			case 0x9001:
			case 0x9004:
				/* TODO: SaveRAM Toggle */
				/* $8000 Switching Mode */
				Bank_Selector = (byte)( Value & 0x02 );
			break;

            case 0xA000:
            case 0xA002:
            case 0xA004:
            case 0xA006:
				/* Set ROM Banks */
				Value %= prg;
				m_CPU.SetPrgBank( 1 , Value );
			break;

			case 0x9000:
			case 0x9002:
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
						m_PPU.SetMirroring( 2 );	 /* One Screen 0x2000 */
					break;
					case 3:
						m_PPU.SetMirroring( 3 );	 /* One Screen 0x2400 */
					break;
				}
			break;

			/*CHR Selection*/
			case 0xB000:
				VBank[ 0 ] = (byte)( ( VBank[ 0 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 0 , VBank[ 0 ] );
			break;

			case 0xB002:
			case 0xB008:
				VBank[ 0 ] = (byte)( ( VBank[ 0 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 0 , VBank[ 0 ] );
			break;

			case 0xB001:
			case 0xB004:
				VBank[ 1 ] = (byte)( ( VBank[ 1 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 1 , VBank[ 1 ] );
			break;

			case 0xB003:
			case 0xB00C:
				VBank[ 1 ] = (byte)( ( VBank[ 1 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 1 , VBank[ 1 ] );
			break;

			case 0xC000:
				VBank[ 2 ] = (byte)( ( VBank[ 2 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 2 , VBank[ 2 ] );
			break;

			case 0xC002:
			case 0xC008:
				VBank[ 2 ] = (byte)( ( VBank[ 2 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 2 , VBank[ 2 ] );
			break;

			case 0xC001:
			case 0xC004:
				VBank[ 3 ] = (byte)( ( VBank[ 3 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 3 , VBank[ 3 ] );
			break;

			case 0xC003:
			case 0xC00C:
				VBank[ 3 ] = (byte)( ( VBank[ 3 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 3 , VBank[ 3 ] );
			break;

			case 0xD000:
				VBank[ 4 ] = (byte)( ( VBank[ 4 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 4 , VBank[ 4 ] );
			break;

			case 0xD002:
			case 0xD008:
				VBank[ 4 ] = (byte)( ( VBank[ 4 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 4 , VBank[ 4 ] );
			break;

			case 0xD001:
			case 0xD004:
				VBank[ 5 ] = (byte)( ( VBank[ 5 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 5 , VBank[ 5 ] );
			break;

			case 0xD003:
			case 0xD00C:
				VBank[ 5 ] = (byte)( ( VBank[ 5 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 5 , VBank[ 5 ] );
			break;

			case 0xE000:
				VBank[ 6 ] = (byte)( ( VBank[ 6 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 6 , VBank[ 6 ] );
			break;

			case 0xE002:
			case 0xE008:
				VBank[ 6 ] = (byte)( ( VBank[ 6 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 6 , VBank[ 6 ] );
			break;

			case 0xE001:
			case 0xE004:
				VBank[ 7 ] = (byte)( ( VBank[ 7 ] & 0xF0 ) | ( Value & 0x0F ) );
				m_PPU.SetChrBank1K( 7 , VBank[ 7 ] );
			break;

			case 0xE003:
			case 0xE00C:
				VBank[ 7 ] = (byte)( ( VBank[ 7 ] & 0x0F) | ( ( Value & 0x0F ) << 4 ) );
				m_PPU.SetChrBank1K( 7 , VBank[ 7 ] );
			break;

			case 0xF000:
				IRQ_Latch = (byte)( ( IRQ_Latch & 0xF0 ) | ( Value & 0x0F ) );
			break;

			case 0xF002:
			case 0xF008:
				IRQ_Latch = (byte)( ( IRQ_Latch & 0x0F ) | ( ( Value & 0x0F ) << 4 ) );
			break;

			case 0xF001:
			case 0xF004:
				IRQ_Enable = (byte)( Value & 0x03 );
				if( ( IRQ_Enable & 0x02 ) != 0 )
				{
					IRQ_Cnt = IRQ_Latch;
					IRQ_Clock = 0;
				}
			break;

			case 0xF003:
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
