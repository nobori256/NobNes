//==========================================================================
// 32K/16K ROM/8K VROM 
// MarioBros
// SuperMarioBros
// http://wiki.nesdev.com/w/index.php/NROM
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper00 : NesMapper
{
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		if( prg > 2 )
			m_CPU.SetPrgBank( 0 , 1 , 2 , 3 );
		else if( prg > 1 )
			m_CPU.SetPrgBank( 0 , 1 , 0 , 1 );
		else
			m_CPU.SetPrgBank( 0 , 0 , 0 , 0 );

		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}
}
