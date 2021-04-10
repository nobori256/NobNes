//==========================================================================
// 2020/05/07 
//  アルマジロ
//==========================================================================
using System;

//==========================================================================
//	@brief
//==========================================================================
public class Mapper118 : NesMapper
{
	private	bool		IRQ_Enable = false;
    private int         IRQ_Counter = 0;
    private ushort prg0 = 0;
    private ushort prg1 = 0;
    private byte[]      reg = new byte[8];

    private byte chr01 = 0;
    private byte chr23 = 0;
    private byte chr4 = 0;
    private byte chr5 = 0;
    private byte chr6 = 0;
    private byte chr7 = 0;
    private ushort IRQ_Latch = 0;

    private int prg8kSize = 0;
    private int vrm8kSize = 0;

    //================================================
    //	@brief	バンク初期化 
    //================================================
    public override void BankInit()
	{
        int prg8kSize = m_PrgRomBankCount * 2;
        int vrm8kSize = m_ChrRomBankCount * 8;


        for (int i = 0; i < 8; i++ )
			reg[i] = 0x00;

		prg0 = 0;
		prg1 = 1;
		SetBank_CPU();

		if(vrm8kSize!=0)
		{
			chr01 = 0;
			chr23 = 2;
			chr4  = 4;
			chr5  = 5;
			chr6  = 6;
			chr7  = 7;

			SetBank_PPU();
		}
		else
		{
			chr01 = 0;
			chr23 = 0;
			chr4  = 0;
			chr5  = 0;
			chr6  = 0;
			chr7  = 0;
		}

		IRQ_Enable = false;	// Disable
		IRQ_Counter = 0;
        IRQ_Latch = 0;
	}



	//================================================
	//	@brief	ROM領域アクセス 
	//	@param	アドレス 
	//	@param	値 
	//================================================
	public override void BankChange( ushort Addr , byte Value )
	{

		switch(Addr & 0xE001 )
		{
			case	0x8000:
				reg[0] = Value;
				SetBank_CPU();
				SetBank_PPU();
			break;
			case	0x8001:
                reg[1] = Value;

                if ((reg[0] & 0x07) < 6)
                {
                    if ((Value & 0x80) != 0)
                        m_PPU.SetScrType(2);
                }
                else
                    m_PPU.SetScrType(3);

                switch (reg[0] & 0x07)
                {
                    case 0x00:
                        if (vrm8kSize != 0)
                        {
                            chr01 = (byte)(Value & 0xFE);
                            SetBank_PPU();
                        }
                        break;
                    case 0x01:
                        if (vrm8kSize != 0)
                        {
                            chr23 = (byte)(Value & 0xFE);
                            SetBank_PPU();
                        }
                        break;
                    case 0x02:
                        if (vrm8kSize != 0)
                        {
                            chr4 = Value;
                            SetBank_PPU();
                        }
                        break;
                    case 0x03:
                        if (vrm8kSize != 0)
                        {
                            chr5 = Value;
                            SetBank_PPU();
                        }
                        break;
                    case 0x04:
                        if (vrm8kSize != 0)
                        {
                            chr6 = Value;
                            SetBank_PPU();
                        }
                        break;
                    case 0x05:
                        if (vrm8kSize != 0)
                        {
                            chr7 = Value;
                            SetBank_PPU();
                        }
                        break;
                    case 0x06:
                        prg0 = Value;
                        SetBank_CPU();
                        break;
                    case 0x07:
                        prg1 = Value;
                        SetBank_CPU();
                        break;
                }
                break;

            case 0xC000:
                reg[4] = Value;
                IRQ_Counter = Value;
                break;
            case 0xC001:
                reg[5] = Value;
                IRQ_Latch = Value;
                break;
            case 0xE000:
                reg[6] = Value;
                IRQ_Enable = false;
                m_CPU.IrqReq = false;
                break;
            case 0xE001:
                reg[7] = Value;
                IRQ_Enable = true;
                break;
        }
    }

    private void HSync(int ScanLine)
    {
        if ((ScanLine >= 0 && ScanLine <= 239))
        {
            //if (nes->ppu->IsDispON())
            {
                if (IRQ_Enable)
                {
                    if ((IRQ_Counter--) == 0)
                    {
                        IRQ_Counter = IRQ_Latch;
                        m_CPU.IrqReq = true;
                    }
                }
            }
        }
    }
    private void SetBank_CPU()
    {
        if ((reg[0] & 0x40)!=0)
            m_CPU.SetPrgBank(prg8kSize - 2, prg1, prg0, prg8kSize - 1);
        else
            m_CPU.SetPrgBank(prg0, prg1, prg8kSize - 2, prg8kSize - 1);
    }

    private void SetBank_PPU()
    {
        if (vrm8kSize != 0)
        {
            if ((reg[0] & 0x80)!=0)
            {
                m_PPU.SetChrBank(chr4, chr5, chr6, chr7, chr01, chr01 + 1, chr23, chr23 + 1);
            }
            else
            {
                m_PPU.SetChrBank(chr01, chr01 + 1, chr23, chr23 + 1, chr4, chr5, chr6, chr7);
            }
        }
    }

}

