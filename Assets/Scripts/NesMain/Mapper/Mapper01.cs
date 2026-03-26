//==========================================================================
// Nintendo MMC1 
// http://wiki.nesdev.com/w/index.php/INES_Mapper_001 
// http://kevtris.org/mappers/mmc1/index.html 
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper01 : NesMapper
{
	private	int						MMCx_SR_SFT = 0;
	private	int						MMCx_SR_TMP = 0x10;
	private	int[]					MMCx_SR_REG = new int[ 4 ];

	public override void BankInit()
	{
		int prg = m_PrgRomBankCount * 2;

        if (m_PrgRomBankCount < 32)
            m_CPU.SetPrgBank(0, 1, prg - 2, prg - 1);
        else
        {
            m_CPU.SetPrgBank(4, 0, 6, 15);
        }
        m_PPU.SetChrBank( 0 , 1 , 2 , 3 , 4 , 5 , 6 , 7 );
	}

	public override void BankChange( ushort Addr , byte Value )
	{
		int		bank;
		int		prg = m_PrgRomBankCount * 2;

		int		reg = ( Addr & 0x7FFF ) >> 13;

		if( ( Value & 0x80 ) != 0 )
		{
			MMCx_SR_SFT = 0;
			MMCx_SR_TMP = 0x10;
		}
		else
		{
			MMCx_SR_TMP >>= 1;
			MMCx_SR_TMP |= ( Value & 1 ) << 4;
			MMCx_SR_SFT += 1;

			if( MMCx_SR_SFT >= 5 )
			{
				MMCx_SR_REG[ reg ] = MMCx_SR_TMP;

				switch( reg )
				{
					// 主制御レジスタ 
					case 0x0000:
						m_PPU.SetScrTypeMMCx( MMCx_SR_REG[ 0 ] & 0x03 );
					break;

					// CHR-BANKレジスタ 
					case 0x0001:
						if( ( MMCx_SR_REG[ 0 ] & 0x10 ) == 0 )
						{
							// 8K 
							bank = ( MMCx_SR_REG[ 1 ] & 0x1e ) << 2;
							m_PPU.SetChrBank( bank + 0 , bank + 1 , bank + 2 , bank + 3 , bank + 4 , bank + 5 , bank + 6 , bank + 7 );
						}
						else
						{
							// 4K 
							bank = ( MMCx_SR_REG[ 1 ] & 0x1f ) << 2;
							m_PPU.SetChrBank( bank + 0 , bank + 1 , bank + 2 , bank + 3 , 4 , 5 , 6 , 7 );
						}
					break;

					// CHR-BANKレジスタ 
					case 0x0002:
						if( ( MMCx_SR_REG[ 0 ] & 0x10 ) == 0 )
						{
							// 8Kの時は何もしません 
						}
						else
						{
							// 4K 
							bank = ( MMCx_SR_REG[ 1 ] & 0x1f ) << 2;
							m_PPU.SetChrBank( 0 , 1 , 2 , 3 , bank + 0 , bank + 1 , bank + 2 , bank + 3 );
						}
					break;


					// PRG-BANKレジスタ 
					case 0x0003:
						// バンク領域サイズ 
						if( ( MMCx_SR_REG[ 0 ] & 0x08 ) == 0 )
						{
							// 32K 
							bank = ( MMCx_SR_REG[ 3 ] & 0x0e ) << 1;
							m_CPU.SetPrgBank( bank + 0 , bank + 1 , bank + 2 , bank + 3 );
						}
						else
						{
							// 16K 
							if( ( MMCx_SR_REG[ 0 ] & 0x04 ) == 0 )
							{
								// $8000-$BFFFが固定 バンク切り替え対象は$C000-$FFFF 
								bank = ( MMCx_SR_REG[ 3 ] & 0x0f ) << 1;
								m_CPU.SetPrgBank( 0 , 1 , bank + 0 , bank + 1 );
							}
							else
							{
								// $C000-$FFFFが固定 バンク切り替え対象は$8000-$FFFF 
								bank = ( MMCx_SR_REG[ 3 ] & 0x0f ) << 1;
								m_CPU.SetPrgBank( bank + 0 , bank + 1 , prg - 2 , prg - 1 );
							}
						}
					break;
				}
				MMCx_SR_SFT = 0;
				MMCx_SR_TMP = 0x10;
			}
		}
	}
}
