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
    public int Mapper4ChrAddressSelect;
    public int Mapper4CommandNumber;
    public int Mapper4PRGAddressSelect;
    public uint TimerIrqCount;
    public bool TimerIrqEnabled;
    public uint TimerIrqReload;


    //================================================
    //	@brief	バンク初期化 
    //================================================
    public override void BankInit()
    {
        int prg = m_PrgRomBankCount * 2;

        m_CPU.SetPrgBank8K(1, prg - 1);
        Mapper4PRGAddressSelect = 0;
        Mapper4ChrAddressSelect = 0;
        m_PPU.SetChrBank(0, 1, 2, 3, 4, 5, 6, 7);
    }



    //================================================
    //	@brief	ROM領域アクセス 
    //	@param	アドレス 
    //	@param	値 
    //================================================
    public override void BankChange(ushort address, byte data)
    {
        if (address == 0x8000)
        {
            Mapper4CommandNumber = data & 0x7;
            Mapper4PRGAddressSelect = data & 0x40;
            Mapper4ChrAddressSelect = data & 0x80;
        }
        else if (address == 0x8001)
        {
            if (Mapper4CommandNumber == 0)
            {
                data = (byte)(data - (data % 2));
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank2K(0, data);
                else
                    m_PPU.SetChrBank2K(2, data);
            }
            else if (Mapper4CommandNumber == 1)
            {
                data = (byte)(data - (data % 2));
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank2K(1, data);
                else
                    m_PPU.SetChrBank2K(3, data);
            }
            else if (Mapper4CommandNumber == 2)
            {
                data = (byte)(data & (m_NesMain.m_PrgRomBankCount * 8 - 1));
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank1K(4, data);
                else
                    m_PPU.SetChrBank1K(0, data);
            }
            else if (Mapper4CommandNumber == 3)
            {
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank1K(5, data);
                else
                    m_PPU.SetChrBank1K(1, data);
            }
            else if (Mapper4CommandNumber == 4)
            {
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank1K(6, data);
                else
                    m_PPU.SetChrBank1K(2, data);
            }
            else if (Mapper4CommandNumber == 5)
            {
                if (Mapper4ChrAddressSelect == 0)
                    m_PPU.SetChrBank1K(7, data);
                else
                    m_PPU.SetChrBank1K(3, data);
            }
            else if (Mapper4CommandNumber == 6)
            {
                if (Mapper4PRGAddressSelect == 0)
                    m_CPU.SetPrgBank8K(0, data * 2);
                else
                    m_CPU.SetPrgBank8K(2, data * 2);
            }
            else if (Mapper4CommandNumber == 7)
                m_CPU.SetPrgBank8K(1, data * 2);

            if (Mapper4PRGAddressSelect == 0)
            {
                m_CPU.SetPrgBank8K(2,((m_NesMain.m_PrgRomBankCount * 4) - 2));
            }
            else
            {
                m_CPU.SetPrgBank8K(0,((m_NesMain.m_PrgRomBankCount * 4) - 2));
            }
            m_CPU.SetPrgBank8K(3,((m_NesMain.m_PrgRomBankCount * 4) - 1));
        }
        else if (address == 0xA000)
        {
            if ((data & 0x1) == 0)
                m_PPU.SetScrMirroringType(2);
            else
                m_PPU.SetScrMirroringType(3);
        }
        else if (address == 0xA001)
        {
            //if ((data & 0x80) == 0)
            //    _map.IsSRamReadOnly = true;
            //else
            //    _map.IsSRamReadOnly = false;
        }
        else if (address == 0xC000)
        {
            TimerIrqReload = data;
        }
        else if (address == 0xC001)
        {
            TimerIrqCount = data;
        }
        else if (address == 0xE000)
        {
            TimerIrqEnabled = false;
            TimerIrqReload = TimerIrqCount;
        }
        else if (address == 0xE001)
        {
            TimerIrqEnabled = true;
        }
    }
    public void TickScanlineTimer()
    {
        if (TimerIrqReload == 0)
        {
            if (TimerIrqEnabled)
            {
                m_CPU.IrqReq = true;
                TimerIrqEnabled = false;
            }
            TimerIrqReload = TimerIrqCount;
        }
        TimerIrqReload -= 1;
    }
}
