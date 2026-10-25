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
		// $8000-$FFFF への書き込みで bit4-6 が $8000-$BFFF の16KBバンク。$C000-$FFFF は最終バンク固定
		int prg = m_PrgRomBankCount * 2;
		int bank = ( ( Value >> 4 ) & 0x07 ) % m_PrgRomBankCount;
		m_CPU.SetPrgBank( bank * 2 + 0 , bank * 2 + 1 , prg - 2 , prg - 1 );
	}

}
