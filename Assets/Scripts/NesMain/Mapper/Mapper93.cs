//==========================================================================
// Sunsoft 74161/32 
// ファンタジーゾーン 
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper93 : NesMapper
{
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		m_CPU.SetPrgBank( 0 , 1 , prg - 2 , prg - 1 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}

	public override void BankChange( ushort Addr , byte Value )
	{
		if( Addr == 0x6000 )
			m_CPU.SetPrgBank( 0 , 1 , Value * 2 + 0 , Value * 2 + 1 );
	}

}
