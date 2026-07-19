using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using CalendarLib;

namespace CPA
{
    public partial class Form1 : Form
    {
        bool mb_isSolar = true;

        int m_year = 0;
        int m_month = 0;
        int m_day = 0;
        string m_name = "";

        bool mb_isValid = false;

        public Form1()
        {
            InitializeComponent();
        }

        Color InvertColor(Color sourceColor)
        {
            return Color.FromArgb(255 - sourceColor.R,
                                  255 - sourceColor.G,
                                  255 - sourceColor.B);
        }

        private void btnInspection_Click(object sender, EventArgs e)
        {
            if (isSolar.Checked)
            {
                mb_isSolar = true;
            }
            else
            {
                mb_isSolar = false;
            }

            mb_isValid = true;

            try
            {
                m_year = int.Parse(cmbYear.Text);
                m_month = int.Parse(cmbMonth.Text);
                m_day = int.Parse(cmbDay.Text);

                m_name = txtName.Text.Trim();
                
                if (String.IsNullOrEmpty(m_name))
                {
                    throw new Exception();
                }
            }
            catch (Exception ex)
            {
                mb_isValid = false;
            }

            if (!mb_isValid)
            {
                MessageBox.Show(this, "이름 및 생년월일을 입력바랍니다", "경고", MessageBoxButtons.OK);
                return;
            }
            else
            {
                AstroCal aCal = new AstroCal();
                AstroCal._YMDHM aLunaYmd;
                AstroCal._YMDHM aSolarYmd;
                AstroCal._YMDHM aSolar60;

                String sol60Year = "";
                String sol60Month = "";
                String sol60Day = "";

                if (mb_isSolar)
                {
                    aLunaYmd = aCal.SolortoLunar(m_year, m_month, m_day);
                    aSolar60 = aCal.SolartoSolar60(m_year, m_month, m_day, 12, 0);
                    
                    sol60Day = aCal.GetSexAgenary(aSolar60.Day);
                    sol60Month = aCal.GetSexAgenary(aSolar60.Mon);
                    sol60Year = aCal.GetSexAgenary(aSolar60.Year);

                    outputBirth.Text = String.Format("{0}년 {1}월 {2}일 (음력){3}년 {4}월 {5}일  {6}年  {7}月  {8}日", m_year, m_month, m_day,
                                                            aLunaYmd.Year, aLunaYmd.Mon, aLunaYmd.Day,
                                                            sol60Year, sol60Month, sol60Day);

                }
                else
                {
                    aSolarYmd = aCal.LunartoSolar(m_year, m_month, m_day, chkYun.Checked);
                    aSolar60 = aCal.SolartoSolar60(aSolarYmd.Year, aSolarYmd.Mon, aSolarYmd.Day, 12, 0);

                    sol60Day = aCal.GetSexAgenary(aSolar60.Day);
                    sol60Month = aCal.GetSexAgenary(aSolar60.Mon);
                    sol60Year = aCal.GetSexAgenary(aSolar60.Year);

                    outputBirth.Text = String.Format("{0}년 {1}월 {2}일 (음력){3}년 {4}월 {5}일  {6}年  {7}月  {8}日", aSolarYmd.Year, aSolarYmd.Mon, aSolarYmd.Day,
                                                            m_year, m_month, m_day,
                                                            sol60Year, sol60Month, sol60Day);

                }
                
                outputName.Text = txtName.Text;
                lblTendency.Text = aCal.GetTendency(aSolar60.Day);

                String strFirstColor = aCal.GetColor(aSolar60.Day, sol60Day.Substring(1, 1));
                String strSecondColor = aCal.GetColor(aSolar60.Day, sol60Month.Substring(1, 1));
                String strThirdColor = aCal.GetColor(aSolar60.Day, sol60Year.Substring(1, 1));

                Color firstColor = aCal.GetColorRGB(aSolar60.Day, sol60Day.Substring(1, 1));
                Color secondColor = aCal.GetColorRGB(aSolar60.Day, sol60Month.Substring(1, 1));
                Color thirdColor = aCal.GetColorRGB(aSolar60.Day, sol60Year.Substring(1, 1));

                lblIntellection.Text = strFirstColor;
                lblIntellection.BackColor = firstColor;
                lblIntellection.ForeColor = InvertColor(firstColor);

                lblBehavior.Text = strSecondColor;
                lblBehavior.BackColor = secondColor;
                lblBehavior.ForeColor = InvertColor(secondColor); ;

                lblForknowledge.Text = strThirdColor;
                lblForknowledge.BackColor = thirdColor;
                lblForknowledge.ForeColor = InvertColor(thirdColor); ;
            }
        }

        private void isLunar_CheckedChanged(object sender, EventArgs e)
        {
            if (isLunar.Checked)
            {
                chkYun.Enabled = true;
            }
            else
            {
                chkYun.Enabled = false;
            }
        }
    }
}
