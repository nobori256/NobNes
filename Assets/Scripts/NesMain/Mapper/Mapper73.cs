//==========================================================================
// Konami VRC3 
// 沙羅曼蛇 
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper73 : NesMapper
{
	private	int			IRQ_Enable = 0;
	private	int			IRQ_Cnt = 0;



	//================================================
	//	@brief	バンク初期化 
	//================================================
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		m_CPU.SetPrgBank( 0 , 1 , prg - 2 , prg - 1 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}



	//================================================
	//	@brief	ROM領域アクセス 
	//	@param	アドレス 
	//	@param	値 
	//================================================
	public override void BankChange( ushort Addr , byte Value )
	{
		int prg = m_PrgRomBankCount * 2;

		switch ( Addr )
		{
			case 0x8000:
				IRQ_Cnt = ( IRQ_Cnt & 0xfff0 ) | ( Value & 0x0f );
			break;

			case 0x9000:
				IRQ_Cnt = ( IRQ_Cnt & 0xff0f ) | ( ( Value & 0x0f ) << 4 );
			break;

			case 0xA000:
				IRQ_Cnt = ( IRQ_Cnt & 0xf0ff ) | ( ( Value & 0x0f ) << 8 );
			break;

			case 0xB000:
				IRQ_Cnt = ( IRQ_Cnt & 0x0fff ) | ( ( Value & 0x0f ) << 12 );
			break;

			case 0xC000:
				IRQ_Enable = Value;
			break;

			case 0xF000:
				Value &= 0x07;
				m_CPU.SetPrgBank( Value * 2 + 0 , Value * 2 + 1 , prg - 2 , prg - 1 );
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
			if ( ( IRQ_Cnt += Cycle ) >= 0xffff )
			{
				IRQ_Cnt &= 0xffff;
				m_CPU.IrqReq = true;
				IRQ_Enable = 0;
			}
		}
	}
}
