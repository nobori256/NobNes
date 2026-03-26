//==========================================================================
// AOROM/AMROM 
//	バトルトード 
// http://wiki.nesdev.com/w/index.php/AxROM
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper07 : NesMapper
{
	public override void BankInit()
	{
		m_CPU.SetPrgBank( 0 , 1 , 2 , 3 );
		m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}



	//================================================
	//	@brief	ROM領域アクセス 
	//	@param	アドレス 
	//	@param	値 
	//================================================
	public override void BankChange( ushort Addr , byte Value )
	{
		var bankNum = ( Value & 0x07 ) * 4;
		m_CPU.SetPrgBank( bankNum + 0 , bankNum + 1 , bankNum + 2 , bankNum + 3 );

		if( ( Value & 0x10 ) != 0 )
		{
			m_PPU.SetMirroring( 2 );
		}
		else
		{
			m_PPU.SetMirroring( 3 );
		}
	}
}
