using System;
using System.Drawing;

namespace CalendarLib
{
	/// <summary>
	/// Calendar에 대한 요약 설명입니다.
	/// </summary>
	public class AstroCal
	{

		public struct _YMDHM
		{
			public int	Year;
			public int	Mon;
			public int	Day;
			public int	Hour;
			public int	Min;

			public bool	LeapMon;
			public bool LargeMon;
			public int	NM;					// Plus or Minus and NAME, s24year / 60  

			public _YMDHM(int y, int m, int d, int h, int M)
			{
				Year = y;
				Mon  = m;
				Day  = d;
				Hour = h;
				Min  = M;

				LeapMon = false;
				LargeMon = false;
				NM = 0;
			}

			public _YMDHM(int y, int m, int d, int h, int M, bool YD, bool LD, int nm)
			{
				Year = y;
				Mon  = m;
				Day  = d;
				Hour = h;
				Min  = M;

				LeapMon = YD;
				LargeMon = LD;
				NM = nm;
			}
		}
	
	
		private static _YMDHM P_U = new _YMDHM(1996,2,4,22,8);	// 기준 양력 - 입춘
		private static _YMDHM M_U = new _YMDHM(1996,2,19,8,30);	// 기준 음력 - 1996년 음력 1월 1일 합삭 일시 

		private static string[] _KWeekDay  = { "일","월","화","수","목","금","토" };
		private static string[] _WeekDay   = { "日","月","火","水","木","金","土" };

		private static string[] _S28Day    = { 
					"角","亢","저","房","心","尾","箕","斗","牛","女","虛","危","室","壁",
					"奎","누","胃","昴","畢","자","參","井","鬼","柳","星","張","翼","진"
		};

		private static  string[]  _Month24Term  = {
			"立春","雨水","驚蟄","春分","淸明","穀雨",
			"立夏","小滿","芒種","夏至","小暑","大暑", 
			"立秋","處暑","白露","秋分","寒露","霜降",
			"立冬","小雪","大雪","冬至","小寒","大寒","立春" 
		};

		private static  string[]  _KMonth24Term  = {
			"입춘","우수","경칩","춘분","청명","곡우", 
			"입하","소만","망종","하지","소서","대서",
			"입추","처서","백로","추분","한로","상강",
			"입동","소설","대설","동지","소한","대한","입춘"
		};

		private static  string[] _SexAgenary  = {
			"甲子","乙丑","丙寅","丁卯","戊辰","己巳","庚午","辛未","壬申","癸酉",
			"甲戌","乙亥","丙子","丁丑","戊寅","己卯","庚辰","辛巳","壬午","癸未",
			"甲申","乙酉","丙戌","丁亥","戊子","己丑","庚寅","辛卯","壬辰","癸巳",
			"甲午","乙未","丙申","丁酉","戊戌","己亥","庚子","辛丑","壬寅","癸卯",
			"甲辰","乙巳","丙午","丁未","戊申","己酉","庚戌","辛亥","壬子","癸丑",
			"甲寅","乙卯","丙辰","丁巳","戊午","己未","庚申","辛酉","壬戌","癸亥" 
		};

        private static string[] _Tendency = {
			"목1형","목2형","화1형","화2형","토1형","토2형","금1형","금2형","수1형","수2형"
		};

        private static string[][] _ColorIdx = {
            new string[] {"亥","子","丑","寅","卯","辰","巳","午","未","申","酉","戌"},
            new string[] {"午","巳","辰","卯","寅","丑","子","亥","戌","酉","申","未"},
            new string[] {"寅","卯","辰","巳","午","未","申","酉","戌","亥","子","丑"},
            new string[] {"酉","申","未","午","巳","辰","卯","寅","丑","子","亥","戌"},
            new string[] {"寅","卯","辰","巳","午","未","申","酉","戌","亥","子","丑"},
            new string[] {"酉","申","未","午","巳","辰","卯","寅","丑","子","亥","戌"},
            new string[] {"巳","午","未","申","酉","戌","亥","子","丑","寅","卯","辰"},
            new string[] {"子","亥","戌","酉","申","未","午","巳","辰","卯","寅","丑"},
            new string[] {"申","酉","戌","亥","子","丑","寅","卯","辰","巳","午","未"},
            new string[] {"卯","寅","丑","子","亥","戌","酉","申","未","午","巳","辰"}
        };

        private static string[] _Color = {
			"오렌지(주홍)", "골드(금색)", "엘루우(노랑)", "인디고(남색)",
            "마젠타(자홍)", "블루(파란색)", "블루그린(청록)", "레드(빨강)",
            "그린(녹색)", "바이올렛(보라)", "터콰이즈(하늘색)", "핑크(분홍색)"
        };
        private static Color[] _ColorRGB = {
			Color.Orange, Color.Gold, Color.Yellow, Color.Indigo,
            Color.Magenta, Color.Blue, Color.LightSeaGreen, Color.Red,
            Color.Green, Color.Violet, Color.Turquoise, Color.Pink
        };

		private static int[] _MonthArray = 
		{
			0,21355,42843,64498,86335,108366,130578,152958,
			175471,198077,220728,243370,265955,288432,310767,332928,
			354903,376685,398290,419736,441060,462295,483493,504693,525949
		};

	

		//////////////////////////////////////////////////////////
		//
		// 입춘 시점에서 24 절기의 시점까지의 길이 (분) 
		// yearmin  = 525948.75;	- 실제 1년 길이 (분)
		// yearmini = 525949;		- 근사치 (오차 3456년에 1일)
/*
		private static int[]  _SOLAR_LAT = 
		{ 
			315,330,345,0,15,30,45,60,75,90,105,120,135,150,165,180,195,210,225,240,255,270,285,300,315
		};
*/

		////////////////////////////////////////////////////////////////////
		//
		//   Index to String
		//

		public string GetWeekDayStr(int syear, int smonth, int sday)
		{
			return (_WeekDay[GetWeekDay(syear, smonth, sday)]);
		}

		public string GetWeekDayStrKor(int syear, int smonth, int sday)
		{
			return (_KWeekDay[GetWeekDay(syear, smonth, sday)]);
		}

		public string GetWeekDayStr(int no)
		{
			no %= 7;
			if(no < 0) no += 7;

			return (_WeekDay[no]);
		}

		public string GetWeekDayStrKor(int no)
		{
			no %= 7;
			if(no < 0) no += 7;

			return (_KWeekDay[no]);
		}

		public string Get24TermStr(int TermNo)
		{
			TermNo %= 24;
			if(TermNo < 0) TermNo += 24;

			return(_Month24Term[TermNo]);
		}

		public string Get24TermStrKor(int TermNo)
		{
			TermNo %= 24;
			if(TermNo < 0) TermNo += 24;

			return(_KMonth24Term[TermNo]);
		}

		public string GetSexAgenary(int no)
		{
			no %= 60;
			if(no < 0) no += 60;

			return (_SexAgenary[no]);
		}

        public string GetTendency(int no)
        {
            no %= 10;
            if (no < 0) no += 10;

            return (_Tendency[no]);
        }

        public string GetColor(int TendType, String colorIdx)
        {
            int findNo=-1;
            TendType %= 10;
            if (TendType < 0) TendType += 10;

            for (int i = 0; i < 12; i++)
            {
                String subStr = _ColorIdx[TendType][i];

                if (colorIdx.Equals(subStr))
                {
                    findNo = i;
                    break;
                }
            }

            if (findNo < 0) return "";
            return (_Color[findNo]);
        }
        public Color GetColorRGB(int TendType, String colorIdx)
        {
            int findNo = -1;
            TendType %= 10;
            if (TendType < 0) TendType += 10;

            for (int i = 0; i < 12; i++)
            {
                String subStr = _ColorIdx[TendType][i];

                if (colorIdx.Equals(subStr))
                {
                    findNo = i;
                    break;
                }
            }

            if (findNo < 0) return Color.Gray;
            return (_ColorRGB[findNo]);
        }
		/////////////////////////////////////////////////////////////////////////////


		public AstroCal()
		{

		}

		// 특정월 마지막 일자 구하기
		public int	LastDayMonth(int year, int month)
		{
			int	day = 31;

			if((month == 4) || (month == 6) || (month == 9) || (month == 11))  day = 30;

			if(month == 2) 
			{
				day = 28;
				if(year % 4 == 0)    day++;
				if(year % 100 == 0)  day--;
				if(year % 400 == 0)  day++;
				if(year % 4000 == 0) day--;
			}

			return (day);
		}

		// 요일 구하기 Use P_U - 기준 
		public int GetWeekDay(int syear, int smonth, int sday)
		{
			int	d = GetDay2YMD(syear,smonth,sday,P_U.Year,P_U.Mon,P_U.Day);

			d %= 7;

			if(d < 0) d += 7;

			return (d);
		}


		//	year의 1월 1일부터 year의 month월, day일까지의 날수계산
		public int	DaysInYear(int year, int month, int day)
		{
			int	i, e = 0;

			for(i = 1; i < month; i++)
			{
				e += 31;
				if((i == 4) || (i == 6) || (i == 9) || (i == 11))  e--;

				if(i == 2) 
				{
					e -= 3;
					if(year % 4 == 0)	 e++;
					if(year % 100 == 0)  e--;
					if(year % 400 == 0)  e++;
					if(year % 4000 == 0) e--;
				}
			}
			return (e + day);
		}

		//	y1,m1,d1일부터 y2,m2,d2까지의 일수 계산 
		public int	GetDay2YMD(int y1, int m1, int d1, int y2, int m2, int d2)
		{
			int	p1,p2,p1n,pp1,pp2,pr,dis,ppp1,ppp2;
			
			if (y2 > y1)
			{
				p2  = DaysInYear(y2,m2,d2);
				p1  = DaysInYear(y1,m1,d1);
				p1n = DaysInYear(y1,12,31);
				pp1 = y1; 
				pp2 = y2 ;
				pr  = -1;
			} 
			else 
			{
				p1  = DaysInYear(y2,m2,d2);
				p1n = DaysInYear(y2,12,31);
				p2  = DaysInYear(y1,m1,d1);
				pp1 = y2; 
				pp2 = y1;
				pr  = +1;
			}

			if (y2 == y1) dis = p2 - p1;
			else
			{
				dis = p1n - p1;
				ppp1 = pp1 + 1;
				ppp2 = pp2 - 1;

				while(ppp1 <= ppp2)
				{
					if( (ppp1 == -9000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 4014377; }
					if( (ppp1 == -8000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 3649135; }
					if( (ppp1 == -7000) && (ppp2 > 1990)) {	ppp1 = 1991; dis += 3283893; }
					if( (ppp1 == -6000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 2918651; }
					if( (ppp1 == -5000) && (ppp2 > 1990)) {	ppp1 = 1991; dis += 2553408; }
					if( (ppp1 == -4000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 2188166; }
					if( (ppp1 == -3000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1822924; }
					if( (ppp1 == -2000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1457682; }
					if( (ppp1 == -1750) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1366371; }
					if( (ppp1 == -1500) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1275060; }
					if( (ppp1 == -1250) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1183750; }
					if( (ppp1 == -1000) && (ppp2 > 1990)) { ppp1 = 1991; dis += 1092439; }
					if( (ppp1 == -750)  && (ppp2 > 1990)) { ppp1 = 1991; dis += 1001128; }
					if( (ppp1 == -500)  && (ppp2 > 1990)) { ppp1 = 1991; dis += 909818;  }
					if( (ppp1 == -250)  && (ppp2 > 1990)) { ppp1 = 1991; dis += 818507;  }
					if( (ppp1 == 0)     && (ppp2 > 1990)) {	ppp1 = 1991; dis += 727197;  }
					if( (ppp1 == 250)   && (ppp2 > 1990)) {	ppp1 = 1991; dis += 635887;  }
					if( (ppp1 == 500)   && (ppp2 > 1990)) {	ppp1 = 1991; dis += 544576;  }
					if( (ppp1 == 750)   && (ppp2 > 1990)) {	ppp1 = 1991; dis += 453266;  }
					if( (ppp1 == 1000)  && (ppp2 > 1990)) {	ppp1 = 1991; dis += 361955;  }
					if( (ppp1 == 1250)  && (ppp2 > 1990)) {	ppp1 = 1991; dis += 270644;  }
					if( (ppp1 == 1500)  && (ppp2 > 1990)) {	ppp1 = 1991; dis += 179334;  }
					if( (ppp1 == 1750)  && (ppp2 > 1990)) { ppp1 = 1991; dis += 88023;   }

					dis += DaysInYear(ppp1,12,31);
					ppp1++;
				}

				dis += p2;
				dis *= pr;
			}

			return dis;
		}
		
		//	특점시점에서 특정시점까지의 시 - 부호주의
		public int  GetHour2YMDHM(int uy, int umm, int ud, int uh, int umin, int y1, int mo1, int d1, int h1, int mm1)
		{	
			long	t = GetMin2YMDHM(uy, umm, ud, uh, umin, y1, mo1, d1, h1, mm1);
			
			int	h = (int)(t / 60);

			return h;
		}


		//	특점시점에서 특정시점까지의 분 - 부호주의
		public long	GetMin2YMDHM(int uy, int umm, int ud, int uh, int umin, int y1, int mo1, int d1, int h1, int mm1)
		{	
			long	dispday, t;
			
			dispday = GetDay2YMD(uy,umm,ud,y1,mo1,d1);
			t = dispday * 24 * 60 + (uh-h1) * 60 + (umin-mm1);

			return t;
		}

		/////////////////////////////////////////////////////////////////////////////////
		//	1996년 2월 4일 22시 8분부터 tmin분 떨어진 날자와 시간을 구하는 프로시져
		//	특정시점(udate)으로부터 tmin분 떨어진 날짜를 구하는 프로시져

		public _YMDHM GetDateByMin(long tmin)
		{
			return (GetDateByMin(tmin, P_U.Year, P_U.Mon, P_U.Day, P_U.Hour, P_U.Min));
		}

		public _YMDHM GetDateByMin(long tmin, int uyear, int umonth, int uday, int uhour, int umin)
		{
			long t;
			int y1, mo1, d1, h1, mi1;
			_YMDHM D_YMD;

			y1 = uyear - (int)(tmin / 525949);

			if (tmin >= 0)
			{
				y1 = y1 + 2;
				do
				{
					y1 = y1 - 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,1,1,0,0);
				} while (t < tmin);

				mo1 = 13 ;
				do
				{
					mo1 = mo1 - 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,1,0,0);
				} while (t < tmin);

				d1 = 32;
				do
				{
					d1 = d1 - 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,0,0);
				} while (t < tmin);

				h1 = 24;
				do
				{
					h1 = h1 - 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,h1,0);
				} while (t < tmin);

				t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,h1,0);
				mi1 =  (int)(t - tmin);
			}
			else
			{
				y1 = y1 - 2 ;
				do
				{
					y1 = y1 + 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,1,1,0,0);
				} while (t >= tmin);

				y1 = y1 - 1;
				mo1 = 0;
				do
				{
					mo1 = mo1 + 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,1,0,0);
				} while (t >= tmin);

				mo1 = mo1 - 1;
				d1 = 0;
				do
				{
					d1 = d1 + 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,0,0);
				} while (t >= tmin);

				d1 = d1 - 1;
				h1 = -1;
				do
				{
					h1 = h1 + 1;
					t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,h1,0);
				} while (t >= tmin);

				h1 = h1 - 1;
				t = GetMin2YMDHM(uyear,umonth,uday,uhour,umin,y1,mo1,d1,h1,0) ;
				mi1 = (int)(t - tmin);
			}

			D_YMD.Year = y1;
			D_YMD.Mon  = mo1;
			D_YMD.Day  = d1;
			D_YMD.Hour = h1;
			D_YMD.Min  = mi1;
	
			//
			D_YMD.NM    = 0;
			D_YMD.LeapMon   = true;
			D_YMD.LargeMon = true;

			return D_YMD;
		}

		// 28수 구하기  Use P_U 
		public int Get28Star(int syear, int smonth, int sday)
		{	
			int	d;

			d = GetDay2YMD(syear,smonth,sday,P_U.Year,P_U.Mon,P_U.Day);

			d -= 11;
			d %= 28;

			if(d < 0) d += 28;

			return d;
		}

		/////////////////////////////////////////////////////////////////////////////
		// solor - 그레고리력 년월일시분
		// so60  - 60년의 배수, so60year
		// so60year,so60month,so60day,so60hour - 60간지의 번호
		// 그레고리력 년월일시분 --->  60년의 배수,세차,월건(태양력),일진,시주

		public _YMDHM SolartoSolar60(_YMDHM S_TM)
		{
			return(SolartoSolar60(S_TM.Year, S_TM.Mon, S_TM.Day, S_TM.Hour, S_TM.Min));
		}

		public _YMDHM SolartoSolar60(int soloryear, int solormonth, int solorday, int solorhour, int solormin)
		{
			long displ2min;
			int  so60, so60year, so60month, so60day, so60hour;
			int	 displ2day, monthmin100, j, t, i;
			_YMDHM SOL60;

			displ2min = GetMin2YMDHM(P_U.Year,P_U.Mon, P_U.Day, P_U.Hour, P_U.Min, soloryear, solormonth, solorday, solorhour, solormin);
			displ2day = GetDay2YMD(P_U.Year, P_U.Mon, P_U.Day, soloryear, solormonth, solorday);

			so60 =  (int)(displ2min / 525949);		// 무인년(1996)입춘시점부터 해당일시까지 경과년수
			if(displ2min >= 0) so60 = so60 + 1;

			so60year = -1 * (so60 % 60);
			so60year = so60year + 12;
			if(so60year < 0)  so60year = so60year + 60;
			if(so60year > 59) so60year = so60year - 60;		// 년주 구함 끝

			monthmin100 = (int)(displ2min % 525949);
			monthmin100 = 525949 - monthmin100;

			if(monthmin100 <  0) monthmin100 = monthmin100 + 525949;
			if(monthmin100 >= 525949) monthmin100 = monthmin100 - 525949;

			so60month = 1;	// 무의미.... 그냥 에러 제게
			for(i = 0; i <= 11; i++) 
			{
				j = i * 2 ;
				if((_MonthArray[j] <= monthmin100) && (monthmin100 < _MonthArray[j+2])) so60month = i;
			}

			i = so60month;
			t = so60year % 10;
			t = t % 5;
			t = t * 12 + 2 + i;

			so60month = t;		//	월주 구함 끝
			if (so60month > 59) so60month = so60month - 60;

			so60day = displ2day % 60;
			so60day = -1 * so60day;
			so60day = so60day + 7;

			if (so60day < 0) so60day = so60day + 60;
			if (so60day > 59) so60day = so60day - 60;		// 일주 구함 끝
			if ( (solorhour == 0) ||  ((solorhour==1) && (solormin < 30)) ) i = 0;
			if ( ((solorhour == 1) && (solormin >= 30)) || (solorhour == 2) ||  ((solorhour == 3) && (solormin < 30)) ) i = 1;
			if ( ((solorhour == 3) && (solormin >= 30 )) || (solorhour == 4) || ((solorhour == 5) && (solormin < 30 )) ) i = 2;
			if ( (( solorhour == 5) && (solormin >= 30 )) || (solorhour == 6) || ((solorhour == 7) && (solormin < 30 )) ) i = 3;
			if ( (( solorhour == 7) && (solormin >= 30 )) || (solorhour == 8) || ((solorhour == 9) && (solormin < 30)) )  i = 4;
			if ( (( solorhour == 9) && (solormin >= 30 )) || (solorhour == 10) || ((solorhour == 11) && (solormin < 30 )) ) i = 5;
			if ( (( solorhour == 11) && (solormin >= 30 )) || (solorhour == 12) || ((solorhour == 13) && (solormin < 30 )) ) i = 6;
			if ( (( solorhour == 13) && (solormin >= 30 )) || (solorhour == 14) || ((solorhour == 15) &&  (solormin < 30 )) ) i = 7;
			if ( (( solorhour == 15) && (solormin >= 30 )) || (solorhour == 16) || ((solorhour == 17) && (solormin < 30 )) ) i = 8;
			if ( (( solorhour == 17) && (solormin >= 30 )) || (solorhour == 18) || ((solorhour == 19) && (solormin < 30 )) ) i = 9;
			if ( (( solorhour == 19) && (solormin >= 30 )) || (solorhour == 20) || ((solorhour == 21) && (solormin < 30 )) ) i = 10;
			if ( (( solorhour == 21) && (solormin >= 30 )) || (solorhour == 22) || ((solorhour == 23) && (solormin < 30 )) ) i = 11;
			if ( ( solorhour == 23) && (solormin >= 30 )) 
			{
				so60day = so60day + 1;
				if (so60day == 60) so60day = 0;
				i = 0;
			}

			t = so60day % 10;
			t = t % 5;
			t = t * 12 + i;
			so60hour = t;	//	시주 구함 끝

			SOL60.NM    = so60;
			SOL60.Year  = so60year;
			SOL60.Mon   = so60month;
			SOL60.Day   = so60day;
			SOL60.Hour  = so60hour;
			SOL60.Min   = 0;
			//
			SOL60.LargeMon = true;
			SOL60.LeapMon   = true;

			return SOL60;
		}

		//
		// 그레고리력 년월일시분 --> 해당일자가 들어있는 시작절기,중기,다음절기
		// Get IMG,MID,OUT   ret S24  

		public _YMDHM Solor24Term(_YMDHM S_TM, out _YMDHM IMG, out _YMDHM MID, out _YMDHM OUT)
		{
			return(Solor24Term(S_TM.Year, S_TM.Mon, S_TM.Day, S_TM.Hour, S_TM.Min, out IMG, out MID, out OUT));
		}

		public _YMDHM Solor24Term(int soloryear, int solormonth, int solorday, int solorhour, int solormin, out _YMDHM IMG, out _YMDHM MID, out _YMDHM OUT)
		{
			int	i, monthmin100, j;
			long tmin, displ2min;
			_YMDHM S24;	

			S24 = SolartoSolar60(soloryear,solormonth,solorday,solorhour,solormin);

			displ2min = GetMin2YMDHM(P_U.Year, P_U.Mon, P_U.Day, P_U.Hour, P_U.Min, soloryear, solormonth, solorday, solorhour, solormin);
			monthmin100 = (int)(displ2min %  525949);
			monthmin100 = 525949 - monthmin100;

			if(monthmin100 < 0) monthmin100 = monthmin100 + 525949 ;
			if(monthmin100 >= 525949) monthmin100 = monthmin100 - 525949;

			i = S24.Mon % 12 - 2;
			if(i == -2) i = 10;
			if(i == -1) i = 11;

			j = i * 2;

			tmin =  displ2min +  (monthmin100 - _MonthArray[j]);
			IMG = GetDateByMin(tmin);
			IMG.NM = i * 2;

			tmin =  displ2min + monthmin100 - _MonthArray[j+1];
			MID = GetDateByMin(tmin);
			MID.NM = i * 2 + 1;

			tmin =  displ2min + monthmin100 - _MonthArray[j+2];
			OUT = GetDateByMin(tmin);
			OUT.NM = i * 2 + 2;

			return S24;

		}

		// //////////////////////////////////////////////////////////////////////////////////////////////////
		//
		//  미지의 각도를 0~360도 이내로 만듬

		public double degreelow(double d)
		{
			long i;
			double di;

			di = d;
			i = (int)(di);
			i = i / 360;
			di = di - ( 360 * i );

			while( (di >= 360) || (di < 0) )
			{
				if (di > 0) di = di - 360;
				else di = di + 360;
			}

			return di;
		}
	

		// /////////////////////////////////////
		// 태양황경과 달황경의 차이
		// 합삭(0),  망(180)

		public double moonsundegree(double day)
		{
			double	sl,smin,sminangle,sd,sreal,ml,mmin,mminangle,msangle,msdangle,md,mreal;

			//  1996년 기준
			sl = day * 0.98564736 + 278.956807;									//	평균 황경 
			smin = 282.869498 + 0.00004708 * day;								//	근일점 황경
			sminangle = Math.PI * (sl-smin) / 180;								//	근점이각
			sd = 1.919 * Math.Sin(sminangle) + 0.02 * Math.Sin(2 * sminangle);	//	황경차
			sreal = degreelow(sl + sd);											//	진황경

			ml = 27.836584 + 13.17639648 * day;									//	평균황경
			mmin = 280.425774 + 0.11140356 * day;								//	근지점 황경
			mminangle = Math.PI * (ml - mmin) / 180;							//	근점이각
			msangle = 202.489407 - 0.05295377 * day;							//	교점황경
			msdangle = Math.PI * (ml - msangle) / 180;							//	교점이각
			md = 5.068889 * Math.Sin(mminangle) + 0.146111 * Math.Sin(2 * mminangle) + 0.01 * Math.Sin(3 * mminangle)
				- 0.238056 * Math.Sin(sminangle) - 0.087778 * Math.Sin(mminangle + sminangle)	//	황경차
				+ 0.048889 * Math.Sin(mminangle - sminangle) - 0.129722 * Math.Sin(2 * msdangle)
				- 0.011111 * Math.Sin(2 * msdangle - mminangle) - 0.012778 * Math.Sin(2 * msdangle + mminangle);
			mreal = degreelow(ml + md);															//	진황경

			return (degreelow(mreal - sreal));
		}

		// /////////////////////////////////////////////////////////
		//	syear,smonth,sday의 전후 합삭일시, 망일시 및 합삭일시 
		//  Get M_I, M_M, M_O
		public	void GetLunarFirst(_YMDHM S_TM, out _YMDHM M_I, out _YMDHM M_M, out _YMDHM M_O)
		{
			GetLunarFirst(S_TM.Year, S_TM.Mon, S_TM.Day, out M_I, out M_M, out M_O);
		}

		public	void GetLunarFirst(int syear, int smonth, int sday, out _YMDHM M_I, out _YMDHM M_M, out _YMDHM M_O)
		{
			double dm,dem,d,de,pd;
			long i;

			dm = GetDay2YMD(syear,smonth,sday,1995,12,31);
			dem = moonsundegree(dm);

			d = dm;
			de = dem;

			while(de > 13.5)
			{
				d = d - 1;
				de = moonsundegree(d);
			}

			while (de >1)
			{
				d = d - 0.04166666666;
				de = moonsundegree(d);
			}


			while(de < 359.99)
			{
				d = d - 0.000694444;
				de = moonsundegree(d);
			}

			d = d + 0.375;
			d = d * 1440;
			i = -1 * (long)(d);

			M_I = GetDateByMin(i,1995,12,31,0,0);

			d = dm;
			de = dem;

			while (de < 346.5)
			{
				d = d + 1;
				de = moonsundegree(d);
			}

			while (de < 359)
			{
				d = d + 0.04166666666;
				de = moonsundegree(d);
			}

			while (de>0.01)
			{
				d = d + 0.000694444;
				de = moonsundegree(d);
			}

			pd = d;
			d = d+0.375;

			d = d * 1440;
			i = -1 * (int)(d);
	
			M_O = GetDateByMin(i,1995,12,31,0,0);
	
			if( (smonth == M_O.Mon) && (sday == M_O.Day))
			{
				M_I.Year = M_O.Year;
				M_I.Mon  = M_O.Mon;
				M_I.Day  = M_O.Day;
				M_I.Hour = M_O.Hour;
				M_I.Min  = M_O.Min;

				d = pd;

				while (de < 347)
				{
					d = d + 1;
					de = moonsundegree(d);
				}

				while (de < 359)
				{
					d = d + 0.04166666666;
					de = moonsundegree(d);
				}

				while (de>0.01)
				{
					d = d + 0.000694444;
					de = moonsundegree(d);
				}

				d = d + 0.375;
				d = d * 1440;
				i = -1 * (int)(d);

				M_O = GetDateByMin(i,1995,12,31,0,0);
			
			}

			d = GetDay2YMD(M_I.Year,M_I.Mon,M_I.Day, 1995,12,31); // 음력 초하루
			d = d + 12; //음력 12일
			de = moonsundegree(d);

			while (de < 166.5)
			{
				d = d + 1;
				de = moonsundegree(d);
			}
		

			while (de < 179)
			{
				d = d + 0.04166666666;
				de = moonsundegree(d);
			}

			while (de < 179.99)
			{
				d = d + 0.000694444;
				de = moonsundegree(d);
			}

			d = d + 0.375;
			d = d * 1440 ;
			i = -1 * (int)(d);

			M_M = GetDateByMin(i,1995,12,31,0,0);

		}

		//
		// 그레고리력 년월일 --> 태음태양력 년,월,일, 평/윤, 대/소
		// Get L_U
		public _YMDHM SolortoLunar(int solyear, int solmon, int solday, _YMDHM T_U)
		{
			long	s0;
			int		i;
			int		midname2;

			_YMDHM L_M, L_M2;
			_YMDHM IMG, MID, OUT;
			_YMDHM M_I, M_M, M_O;
			_YMDHM WRK_U;

			L_M.LeapMon	= T_U.LeapMon;
			L_M.LargeMon = T_U.LargeMon;
			L_M.Hour = T_U.Hour;
			L_M.Min = T_U.Min;
			L_M.NM = T_U.NM;

			GetLunarFirst(solyear,solmon,solday, out M_I, out M_M, out M_O);

			L_M.Day = GetDay2YMD(solyear,solmon,solday,M_I.Year,M_I.Mon,M_I.Day) + 1;

			i = Math.Abs(GetDay2YMD(M_I.Year,M_I.Mon,M_I.Day,M_O.Year,M_O.Mon,M_O.Day));
			if (i == 30) L_M.LargeMon = true ;
			if (i == 29) L_M.LargeMon = false ;

			Solor24Term(M_I.Year,M_I.Mon,M_I.Day,M_I.Hour,M_I.Min, out IMG, out MID, out OUT);	//, {true,i,lnp, }

			midname2 = MID.NM + 2;
			if(midname2 > 24) midname2 = 1;
			s0 = _MonthArray[midname2] - _MonthArray[MID.NM];
			if(s0 < 0) s0 = s0 + 525949;
			s0 = -1 * s0;

			WRK_U = GetDateByMin(s0, MID.Year,MID.Mon,MID.Day,MID.Hour,MID.Min);

			if( ((MID.Mon == M_I.Mon) && (MID.Day >= M_I.Day)) ||  ((MID.Mon == M_O.Mon) &&  (MID.Day < M_O.Day)) )
			{
				L_M.Mon = (MID.NM - 1) / 2 + 1;
				L_M.LeapMon = false;
			}
			else if( ((WRK_U.Mon == M_O.Mon) && (WRK_U.Day < M_O.Day)) || ((WRK_U.Mon == M_I.Mon) && (WRK_U.Day >= M_I.Day)) )
			{
				L_M.Mon = (midname2 - 1) / 2 + 1;
				L_M.LeapMon = false;
			}
			else
			{
				if( (M_I.Mon  < WRK_U.Mon) && (WRK_U.Mon < M_O.Mon) )
				{
					L_M.Mon = (midname2 -1) / 2 + 1;
					L_M.LeapMon = false;
				} 
				else
				{
					L_M.Mon = (MID.NM - 1) / 2 + 1;
					L_M.LeapMon = true;
				}
			}

			L_M.Year = M_I.Year;
			if( (L_M.Mon == 12) && (M_I.Mon == 1)) L_M.Year = L_M.Year - 1;

			if( ((L_M.Mon == 11) && L_M.LeapMon) || (L_M.Mon == 12) || (L_M.Mon < 6))
			{
				WRK_U = GetDateByMin(2880, M_I.Year, M_I.Mon, M_I.Day, M_I.Hour, M_I.Min);

				// 재귀 함수 ?????
				L_M2 = SolortoLunar(WRK_U.Year, WRK_U.Mon, WRK_U.Day, L_M);

				L_M2.Day = L_M.Mon - 1;
				if(L_M2.Day == 0) L_M2.Day = 12;

				if(L_M2.Day == L_M2.Mon)
				{
					if(L_M.LeapMon) L_M.LeapMon = false;
				}
				else
				{
					if(L_M.LeapMon)
					{
						if (L_M.Mon != L_M2.Mon)
						{
							L_M.Mon = L_M.Mon - 1;
							if(L_M.Mon == 0) L_M.Year = L_M.Year - 1;
							if(L_M.Mon == 0) L_M.Mon = 12;
							L_M.LeapMon = false;
						}
					}
					else
					{
						if(L_M.Mon == L_M2.Mon)
						{
							L_M.LeapMon = true;
						}
						else
						{
							L_M.Mon = L_M.Mon - 1;
							if(L_M.Mon == 0) L_M.Year = L_M.Year - 1;
							if(L_M.Mon == 0) L_M.Mon = 12;
						}
					}
				}
			}

			return L_M;
		}

		//
		// 그레고리력 년월일 --> 태음태양력 년,월,일, 평/윤, 대/소
		// Get L_U
		public _YMDHM SolortoLunar(int solyear, int solmon, int solday)
		{
			long	s0;
			int		i;
			int		midname2;

			_YMDHM L_M, L_M2;
			_YMDHM IMG, MID, OUT;
			_YMDHM M_I, M_M, M_O;
			_YMDHM WRK_U;


			L_M.Hour = 0;
			L_M.Min = 0;
			L_M.NM = 0;

			GetLunarFirst(solyear,solmon,solday, out M_I, out M_M, out M_O);

			L_M.Day = GetDay2YMD(solyear,solmon,solday,M_I.Year,M_I.Mon,M_I.Day) + 1;
			L_M.LeapMon = false;
			L_M.LargeMon = false;

			i = Math.Abs(GetDay2YMD(M_I.Year,M_I.Mon,M_I.Day,M_O.Year,M_O.Mon,M_O.Day));
			if (i == 30) L_M.LargeMon = true ;
			if (i == 29) L_M.LargeMon = false ;

			Solor24Term(M_I.Year,M_I.Mon,M_I.Day,M_I.Hour,M_I.Min, out IMG, out MID, out OUT);

			midname2 = MID.NM + 2;
			if(midname2 > 24) midname2 = 1;
			s0 = _MonthArray[midname2] - _MonthArray[MID.NM];
			if(s0 < 0) s0 = s0 + 525949;
			s0 = -1 * s0;

			WRK_U = GetDateByMin(s0, MID.Year,MID.Mon,MID.Day,MID.Hour,MID.Min);

			if( ((MID.Mon == M_I.Mon) && (MID.Day >= M_I.Day)) ||  ((MID.Mon == M_O.Mon) &&  (MID.Day < M_O.Day)) )
			{
				L_M.Mon = (MID.NM - 1) / 2 + 1;
				L_M.LeapMon = false;
			}
			else if( ((WRK_U.Mon == M_O.Mon) && (WRK_U.Day < M_O.Day)) || ((WRK_U.Mon == M_I.Mon) && (WRK_U.Day >= M_I.Day)) )
			{
				L_M.Mon = (midname2 - 1) / 2 + 1;
				L_M.LeapMon = false;
			}
			else
			{
				if( (M_I.Mon  < WRK_U.Mon) && (WRK_U.Mon < M_O.Mon) )
				{
					L_M.Mon = (midname2 -1) / 2 + 1;
					L_M.LeapMon = false;
				} 
				else
				{
					L_M.Mon = (MID.NM - 1) / 2 + 1;
					L_M.LeapMon = true;
				}
			}

			L_M.Year = M_I.Year;
			if( (L_M.Mon == 12) && (M_I.Mon == 1)) L_M.Year = L_M.Year - 1;

			if( ((L_M.Mon == 11) && L_M.LeapMon) || (L_M.Mon == 12) || (L_M.Mon < 6))
			{
				WRK_U = GetDateByMin(2880, M_I.Year, M_I.Mon, M_I.Day, M_I.Hour, M_I.Min);

				// 재귀 함수 ?????
				L_M2 = SolortoLunar(WRK_U.Year, WRK_U.Mon, WRK_U.Day);

				L_M2.Day = L_M.Mon - 1;
				if(L_M2.Day == 0) L_M2.Day = 12;

				if(L_M2.Day == L_M2.Mon)
				{
					if(L_M.LeapMon) L_M.LeapMon = false;
				}
				else
				{
					if(L_M.LeapMon)
					{
						if (L_M.Mon != L_M2.Mon)
						{
							L_M.Mon = L_M.Mon - 1;
							if(L_M.Mon == 0) L_M.Year = L_M.Year - 1;
							if(L_M.Mon == 0) L_M.Mon = 12;
							L_M.LeapMon = false;
						}
					}
					else
					{
						if(L_M.Mon == L_M2.Mon)
						{
							L_M.LeapMon = true;
						}
						else
						{
							L_M.Mon = L_M.Mon - 1;
							if(L_M.Mon == 0) L_M.Year = L_M.Year - 1;
							if(L_M.Mon == 0) L_M.Mon = 12;
						}
					}
				}
			}

			return L_M;
		}
		
		//
		// 태음태양력 년월일,평/윤 --> 그레고리력 년월일
		//
		public _YMDHM LunartoSolar(int lyear, int lmonth, int lday, bool moonyun)
		{
			long	tmin;

			_YMDHM S_M, L_M, T_M, T_O;
			_YMDHM IMG, MID, OUT;
			_YMDHM M_I, M_M, M_O;
			_YMDHM WRK_U;

			S_M.Year = 0;
			S_M.Mon  = 0;
			S_M.Day  = 0;

			S_M.LeapMon = false;
			S_M.LargeMon = false;
			S_M.Hour = 0;
			S_M.Min = 0;
			S_M.NM = 0;

			Solor24Term(lyear,2,15,0,0, out IMG, out MID, out OUT);
		
			MID.NM  = lmonth * 2 - 1;
			tmin = -1 * _MonthArray[MID.NM];

			WRK_U = GetDateByMin(tmin, IMG.Year, IMG.Mon, IMG.Day, IMG.Hour, IMG.Min);

			GetLunarFirst(WRK_U.Year, WRK_U.Mon, WRK_U.Day, out M_I, out M_M, out M_O);

			T_M.Year = M_I.Year;
			T_M.Mon  = M_I.Mon;
			T_M.Day  = M_I.Day;
			T_O.Year = M_O.Year;
			T_O.Mon  = M_O.Mon;
			T_O.Day  = M_O.Day;

			L_M = SolortoLunar(M_I.Year, M_I.Mon, M_I.Day);

			if( (lyear == L_M.Year) && (lmonth == L_M.Mon) )
			{
				// 평달,윤달
				tmin = -1440 * lday + 10;
				S_M = GetDateByMin(tmin, T_M.Year, T_M.Mon, T_M.Day,0,0);

				if(moonyun)
				{
					S_M.LeapMon = true;
					L_M = SolortoLunar(T_O.Year, T_O.Mon, T_O.Day, L_M);	// HJK

					if( (L_M.Year == lyear) && (lmonth == L_M.Mon) )
					{
						tmin = -1440 * lday + 10;
						S_M = GetDateByMin(tmin, T_O.Year, T_O.Mon, T_O.Day,0,0);
					}
				}
			}
			else
			{
				//	중기가 두번든 달의 전후
				L_M = SolortoLunar(T_O.Year, T_O.Mon, T_O.Day, L_M);	// HJK

				if( (L_M.Year == lyear) && (lmonth == L_M.Mon) )
				{
					tmin = -1440 * lday + 10;
					S_M = GetDateByMin(tmin, T_O.Year, T_O.Mon, T_O.Day,0,0);
				}
			}	
			return S_M;
		}

	}
}
