//==========================================================================
// CNROM 
//	ソロモンの鍵 
//	アルカノイド 
// http://wiki.nesdev.com/w/index.php/INES_Mapper_003
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper03 : NesMapper
{
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		if( prg > 2 )
			m_CPU.SetPrgBank( 0 , 1 , 2 , 3 );
		else
			m_CPU.SetPrgBank( 0 , 1 , 0 , 1 );

		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}

	public override void BankChange( ushort Addr , byte Value )
	{
		Value &= (byte)( m_ChrRomBankCount - 1 );

		var bank = Value << 3;
		m_PPU.SetChrBank( bank + 0 , bank + 1 , bank + 2 , bank + 3 , bank + 4 , bank + 5 , bank + 6 , bank + 7 );
	}
}
