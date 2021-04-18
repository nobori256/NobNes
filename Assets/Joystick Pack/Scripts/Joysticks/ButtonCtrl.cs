using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonCtrl : MonoBehaviour
{
    static public byte[] m_PadData = new byte[(int)NesCPU.PAD.NES_PAD_MAX];	// 実行機の入力情報 

    public VariableJoystick joystick;
    public ButtonState buttonA;
    public ButtonState buttonB;
    public ButtonState start;
    public ButtonState select;


    // 更新時に呼ばれる
    void Update()
    {
        m_PadData[(int)NesCPU.PAD.NES_PAD_ST] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_SE] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_A] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_B] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_U] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_D] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_R] = 0;
        m_PadData[(int)NesCPU.PAD.NES_PAD_L] = 0;

        JoyGet(joystick.Direction);
        m_PadData[(int)NesCPU.PAD.NES_PAD_ST] = Convert.ToByte(start.IsPressed());
        m_PadData[(int)NesCPU.PAD.NES_PAD_SE] = Convert.ToByte(select.IsPressed());
        m_PadData[(int)NesCPU.PAD.NES_PAD_A] = Convert.ToByte(buttonA.IsPressed());
        m_PadData[(int)NesCPU.PAD.NES_PAD_B] = Convert.ToByte(buttonB.IsPressed());
    }

    private void JoyGet(Vector2 dir)
    {
        int i;
        double x, y;

        x = dir.x;
        y = dir.y;
        if (y == 0 && x == 0)
            return;

        //境界のベクトル 境界ベクトルは8本ですがそのうち4つあれば計算できます。
        //固定値なのであらかじめ計算しておくとよいでしょう。
        double[] work_vx = new double[4];
        double[] work_vy = new double[4];
        double rad;

        for (i = 0; i < 4; i++)
        {
            rad = ((22.5 + i * 45) * Mathf.PI) / 180;

            work_vx[i] = Mathf.Cos((float)rad);
            work_vy[i] = Mathf.Sin((float)rad);
        }

        //各ベクトルと内積を行い結果を格納します
        double[] dot_result = new double[8];
        for (i = 0; i < 4; i++)
        {
            dot_result[i] = work_vx[i] * x + work_vy[i] * y;

            //反対側ベクトルの内積値は符号反転でよい
            dot_result[i + 4] = -dot_result[i];
        }

        //境界ベクトル上に入力点があった場合は、半時計周りにある方向を優先します
        if (dot_result[0] > 0 && dot_result[3] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_U] = 1;
            return;
        }
        if (dot_result[1] > 0 && dot_result[4] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_L] = 1;
            m_PadData[(int)NesCPU.PAD.NES_PAD_U] = 1;
            return;
        }
        if (dot_result[2] > 0 && dot_result[5] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_L] = 1;
            return;
        }
        if (dot_result[3] > 0 && dot_result[6] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_L] = 1;
            m_PadData[(int)NesCPU.PAD.NES_PAD_D] = 1;
            return;
        }
        if (dot_result[4] > 0 && dot_result[7] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_D] = 1;
            return;
        }
        if (dot_result[5] > 0 && dot_result[0] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_R] = 1;
            m_PadData[(int)NesCPU.PAD.NES_PAD_D] = 1;
            return;
        }
        if (dot_result[6] > 0 && dot_result[1] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_R] = 1;
            return;
        }
        if (dot_result[7] > 0 && dot_result[2] >= 0)
        {
            m_PadData[(int)NesCPU.PAD.NES_PAD_R] = 1;
            m_PadData[(int)NesCPU.PAD.NES_PAD_U] = 1;
            return;
        }
    }
}