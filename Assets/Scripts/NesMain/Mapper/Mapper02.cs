//==========================================================================
// UNROM 
//	ロックマン 
//	悪魔城ドラキュラ(カセット版) 
//	魂斗羅 
//	メタルギア 
// http://wiki.nesdev.com/w/index.php/UxROM 
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper02 : NesMapper
{
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

		m_CPU.SetPrgBank( 0 , 1 , prg - 2 , prg - 1 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}

	public override void BankChange( ushort Addr , byte Value )
	{
		int prg = m_PrgRomBankCount * 2;

		Value &= (byte)( m_PrgRomBankCount - 1 );
		m_CPU.SetPrgBank( Value * 2 , Value * 2 + 1 , prg - 2 , prg - 1 );
	}
}
