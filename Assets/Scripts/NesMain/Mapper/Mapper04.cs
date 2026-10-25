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
public class Mapper04 : NesMapper
{
    private byte[] m_Reg = new byte[8];         // R0-R7 バンクレジスタ
    private int m_BankSelect;                   // $8000 に書かれた値（bit0-2:対象レジスタ bit6:PRGモード bit7:CHR反転）
    private int m_IrqLatch;                     // $C000 リロード値
    private int m_IrqCounter;                   // スキャンラインカウンタ
    private bool m_IrqReload;                   // $C001 による次回リロード要求
    private bool m_IrqEnable;                   // $E000/$E001


    //================================================
    //	@brief	バンク初期化 
    //================================================
    public override void BankInit()
    {
        m_Reg[0] = 0;
        m_Reg[1] = 2;
        m_Reg[2] = 4;
        m_Reg[3] = 5;
        m_Reg[4] = 6;
        m_Reg[5] = 7;
        m_Reg[6] = 0;
        m_Reg[7] = 1;
        m_BankSelect = 0;

        m_IrqLatch = 0;
        m_IrqCounter = 0;
        m_IrqReload = false;
        m_IrqEnable = false;

        SetBankCpu();
        SetBankPpu();
    }



    //================================================
    //	@brief	ROM領域アクセス 
    //	@param	アドレス 
    //	@param	値 
    //================================================
    public override void BankChange(ushort address, byte data)
    {
        switch (address & 0xE001)
        {
            case 0x8000:
                m_BankSelect = data;
                SetBankCpu();
                SetBankPpu();
                break;

            case 0x8001:
                m_Reg[m_BankSelect & 0x07] = data;
                SetBankCpu();
                SetBankPpu();
                break;

            case 0xA000:
                // 4画面構成のカートリッジはミラーリングを切り替えない
                if ((m_NesMain.m_RomImage[6] & 0x08) == 0)
                    m_PPU.SetScrTypeMMCx(((data & 0x1) == 0) ? 2 : 3);
                break;

            case 0xA001:
            //if ((data & 0x80) == 0)
            //    _map.IsSRamReadOnly = true;
            //else
            //    _map.IsSRamReadOnly = false;
                break;

            case 0xC000:
                m_IrqLatch = data;
                break;

            case 0xC001:
                m_IrqCounter = 0;
                m_IrqReload = true;
                break;

            case 0xE000:
                m_IrqEnable = false;
                m_CPU.IrqReq = false;
                break;

            case 0xE001:
                m_IrqEnable = true;
                break;
        }
    }

    // 描画中の各ライン(0-239)とプリレンダーライン(261)でカウンタを1つ進める
    // 実機はPPU A12の立ち上がりで数えるが、通常の使い方では1ライン1回になる
    public override void HSync(int ScanLine)
    {
        if (ScanLine >= 240 && ScanLine != 261)
            return;

        byte ctrl2 = m_CPU.Read08(NesCPU.REG_PPUCTRL2);
        if ((ctrl2 & (NesCPU.REG_PPUCTRL2_BGENABLE | NesCPU.REG_PPUCTRL2_SPRENABLE)) == 0)
            return;

        if (m_IrqCounter == 0 || m_IrqReload)
        {
            m_IrqCounter = m_IrqLatch;
            m_IrqReload = false;
        }
        else
        {
            m_IrqCounter--;
        }

        if (m_IrqCounter == 0 && m_IrqEnable)
            m_CPU.IrqReq = true;
    }

    private void SetBankCpu()
    {
        int prg8k = m_PrgRomBankCount * 2;
        int r6 = m_Reg[6] % prg8k;
        int r7 = m_Reg[7] % prg8k;

        if ((m_BankSelect & 0x40) == 0)
            m_CPU.SetPrgBank(r6, r7, prg8k - 2, prg8k - 1);
        else
            m_CPU.SetPrgBank(prg8k - 2, r7, r6, prg8k - 1);
    }

    private void SetBankPpu()
    {
        // CHR-RAM(バンク数0)の場合は8KB分だけ
        int chr1k = (m_ChrRomBankCount == 0) ? 8 : m_ChrRomBankCount * 8;
        int r0 = (m_Reg[0] & 0xFE) % chr1k;
        int r1 = (m_Reg[1] & 0xFE) % chr1k;
        int r2 = m_Reg[2] % chr1k;
        int r3 = m_Reg[3] % chr1k;
        int r4 = m_Reg[4] % chr1k;
        int r5 = m_Reg[5] % chr1k;

        if ((m_BankSelect & 0x80) == 0)
            m_PPU.SetChrBank(r0, r0 + 1, r1, r1 + 1, r2, r3, r4, r5);
        else
            m_PPU.SetChrBank(r2, r3, r4, r5, r0, r0 + 1, r1, r1 + 1);
    }
}
