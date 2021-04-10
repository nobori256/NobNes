//==========================================================================
// 2020/05/06
// …ŒË‰©–å 
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper89 : NesMapper
{
	public override void BankInit()
	{
        int prg = m_PrgRomBankCount * 2;
        m_CPU.SetPrgBank( 0 , 1 , prg - 2, prg - 1);
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}

	public override void BankChange( ushort Addr , byte Value )
	{
		if( ( Addr & 0xFF00 ) == 0xC000 )
		{
			m_CPU.SetPrgBank16K( 4, ( Value & 0x70 ) >> 4 );
			m_PPU.SetChrBank8K(((Value & 0x80) >> 4) | (Value & 0x07));

			if((Value & 0x08 )!=0)
                m_PPU.SetScrType( 2 );
			else
                m_PPU.SetScrType( 3 );
		}
	}
}
