//==========================================================================
// 2020/05/07 
//  ギミック！	タイトル画面の雲のプライオリティがおかしい
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper69 : NesMapper
{
	private	bool		IRQ_Enable = false;
	private	bool		IRQ_CounterEnable = false;
	private int			IRQ_Counter = 0;
	private ushort		prg = 0;



	//================================================
	//	@brief	バンク初期化 
	//================================================
	public override void BankInit()
	{
		int prg = m_PrgRomBankCount*2;

		m_CPU.SetPrgBank(0,1, prg - 2, prg - 1);
		m_PPU.SetChrBank( 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 );
	}



	//================================================
	//	@brief	ROM領域アクセス 
	//	@param	アドレス 
	//	@param	値 
	//================================================
	public override void BankChange( ushort Addr , byte Value )
	{
		switch ( Addr & 0xE000)
		{
			case 0x8000:
				prg = Value;
			break;

			case 0xA000:
				switch(prg&0x0F)
				{
					case 0x00:
					case 0x01:
					case 0x02:
					case 0x03:
					case 0x04:
					case 0x05:
					case 0x06:
					case 0x07:
						m_PPU.SetChrBank1K(prg&0x07,Value);
						break;
					case 0x08:
						// bit6=0 で $6000-$7FFF にROM、1 でRAM
						if((Value&0x40)==0)
						{
							m_CPU.SetPrg8KBank(3, Value & 0x3F);
							m_CPU.m_SramWritable = false;
						}
						else
						{
							m_CPU.SetSramBank();
							m_CPU.m_SramWritable = true;
						}
						break;
					case 0x09:
						m_CPU.SetPrg8KBank(4,Value);
						break;
					case 0x0A:
						m_CPU.SetPrg8KBank(5,Value);
						break;
					case 0x0B:
						m_CPU.SetPrg8KBank(6,Value);
						break;
					case 0x0C:
						Value &= 3;
						if (Value == 0)
							m_PPU.SetScrType(1);
						else if (Value == 1)
							m_PPU.SetScrType(0);
						else if (Value == 2)
							m_PPU.SetScrType(3);
						else if (Value == 3)
							m_PPU.SetScrType(2);
						break;
					case 0x0D:
						// bit0:IRQ発生許可 bit7:カウンタ動作 書き込みでIRQは取り下げられる
						IRQ_Enable = ( Value & 0x01 ) != 0;
						IRQ_CounterEnable = ( Value & 0x80 ) != 0;
						m_CPU.IrqReq = false;
						break;

					case 0x0E:
						IRQ_Counter = (IRQ_Counter & 0xFF00) | Value;
						break;
					case 0x0F:
						IRQ_Counter = (IRQ_Counter & 0x00FF) | ( Value << 8 );
						break;
				}
			break;

			case 0xC000:
			case 0xE000:
			break;
		}
	}



	//public override void HSync(int ScanLine)
	//{
	//	if (IRQ_Enable)
	//	{
	//		IRQ_Counter -= 114;
	//		if (IRQ_Counter <= 0)
	//		{
	//			IRQ_Counter = 0xFFFF;
	//			IRQ_Enable = false;
	//			m_CPU.IrqReq = true;
	//		}
	//	}
	//}

	//================================================
	//	@brief	IRQカウンタ 
	//	@return	加算サイクル値 
	//================================================
	public override void Cycle( int Cycle )
	{
		if(IRQ_CounterEnable)
		{
			// 16bitカウンタが $0000 → $FFFF に回り込んだ時にIRQ
			IRQ_Counter -= Cycle;
			if (IRQ_Counter < 0)
			{
				IRQ_Counter += 0x10000;
				if (IRQ_Enable)
					m_CPU.IrqReq = true;
			}
		}
	}
}
