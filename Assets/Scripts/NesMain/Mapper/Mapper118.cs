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
    private bool IRQ_Reload = false;

    private int prg8kSize = 0;
    private int vrm8kSize = 0;

    //================================================
    //	@brief	バンク初期化 
    //================================================
    public override void BankInit()
	{
        prg8kSize = m_PrgRomBankCount * 2;
        vrm8kSize = m_ChrRomBankCount * 8;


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
        IRQ_Reload = false;
        SetBank_Mirror();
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
				SetBank_Mirror();
			break;
			case	0x8001:
                reg[1] = Value;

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
                SetBank_Mirror();
                break;

            case 0xC000:
                reg[4] = Value;
                IRQ_Latch = Value;
                break;
            case 0xC001:
                reg[5] = Value;
                IRQ_Counter = 0;
                IRQ_Reload = true;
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

    public override void HSync(int ScanLine)
    {
        if ((ScanLine >= 0 && ScanLine <= 239) || ScanLine == 261)
        {
            //if (nes->ppu->IsDispON())
            byte ctrl2 = m_CPU.Read08(NesCPU.REG_PPUCTRL2);
            if ((ctrl2 & (NesCPU.REG_PPUCTRL2_BGENABLE | NesCPU.REG_PPUCTRL2_SPRENABLE)) != 0)
            {
                if (IRQ_Counter == 0 || IRQ_Reload)
                {
                    IRQ_Counter = IRQ_Latch;
                    IRQ_Reload = false;
                }
                else
                {
                    IRQ_Counter--;
                }

                if (IRQ_Counter == 0 && IRQ_Enable)
                    m_CPU.IrqReq = true;
            }
        }
    }
    private void SetBank_CPU()
    {
        int p0 = prg0 % prg8kSize;
        int p1 = prg1 % prg8kSize;
        if ((reg[0] & 0x40)!=0)
            m_CPU.SetPrgBank(prg8kSize - 2, p1, p0, prg8kSize - 1);
        else
            m_CPU.SetPrgBank(p0, p1, prg8kSize - 2, prg8kSize - 1);
    }

    // TxSROM はCHRバンク値のbit7でネームテーブル(CIRAM A10)を選ぶ
    // 2KBバンク側($0000-$0FFF)ならR0/R1、反転時は1KBバンクR2-R5が対応する
    private void SetBank_Mirror()
    {
        if ((reg[0] & 0x80) == 0)
        {
            m_PPU.SetScrMirroringBase(0, chr01 >> 7);
            m_PPU.SetScrMirroringBase(1, chr01 >> 7);
            m_PPU.SetScrMirroringBase(2, chr23 >> 7);
            m_PPU.SetScrMirroringBase(3, chr23 >> 7);
        }
        else
        {
            m_PPU.SetScrMirroringBase(0, chr4 >> 7);
            m_PPU.SetScrMirroringBase(1, chr5 >> 7);
            m_PPU.SetScrMirroringBase(2, chr6 >> 7);
            m_PPU.SetScrMirroringBase(3, chr7 >> 7);
        }
    }

    private int ChrBank(int bank)
    {
        return (bank & 0x7F) % vrm8kSize;
    }

    private void SetBank_PPU()
    {
        if (vrm8kSize != 0)
        {
            if ((reg[0] & 0x80)!=0)
            {
                m_PPU.SetChrBank(ChrBank(chr4), ChrBank(chr5), ChrBank(chr6), ChrBank(chr7), ChrBank(chr01), ChrBank(chr01 + 1), ChrBank(chr23), ChrBank(chr23 + 1));
            }
            else
            {
                m_PPU.SetChrBank(ChrBank(chr01), ChrBank(chr01 + 1), ChrBank(chr23), ChrBank(chr23 + 1), ChrBank(chr4), ChrBank(chr5), ChrBank(chr6), ChrBank(chr7));
            }
        }
    }

}

