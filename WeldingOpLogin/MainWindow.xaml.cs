
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WeldingOpLogin
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        const int countStations = 6; //кол-во станций пайки
        private HidComReader.Reader hidReader;//для пропусков с декабря 2025 года

        readonly bool cUseTestDB = false;
        const int cLineNumber = 1;
        readonly Button[] gBtnInPoints = new Button[countStations]; //buttons for login and show info
        readonly Button[] gBtnOutPoints = new Button[countStations]; //buttons for logout
        readonly BekoLogFile myLog = new BekoLogFile();
        BekoSickTCP mySick; //работа со сканером
        readonly int cSickLocation;//эту локацию будем писать в таблицу [FIXEDBARCODE]
        private System.Timers.Timer timerHideBarcode; //будем стирать Barcode 
        const int cTimeToHideBarcodeSec = 15; //через это время будем стирать Barcode

        System.Timers.Timer timerToReadCard; //для отмены регистрации по истечении таймаута
        const int timeToReadCard = 15;
        int timeToReadCardDec = timeToReadCard;

        private readonly bool cAutoLogoutShiftEnd = false;
        private readonly int сMaxHoursToFindNextShift = 72;
        System.Timers.Timer timerToAutoShiftEndLogout; //авторазлогин в конце смены
        DateTime? timeToGlobalLogout = null;

        private readonly bool сAutoLogoutMaxTimeEnable = false;
        private readonly int cMaxHoursToIndividAutoLogout = 12;
        readonly System.Timers.Timer[] timerToIndivAutoLogout = new System.Timers.Timer[countStations]; //индивидуальный авторазлогин по истечении таймаута

        BekoSQL myBekoSql_BekoLLCSQL; //работа FixedBarcode, Operator_Login, ShiftTimelines - brkirsqldb1.[BekoLLCSQL]
        BekoSQL myBekoSql_HRM83; //работа с 1С - получение ФИО по табельному номеру. BRKIR164V.[HRM83]

        private int numStationInProgressHide = 0; //для срабатывания события
        public int NumStationInProgress //взводим, когда ждем реакции от карты
        {
            get
            { return numStationInProgressHide; }
            set { OnNumStationInProgressChange(value); numStationInProgressHide = value; }
        }
        OneStation stationInProgress = new OneStation(); //заполняем по мере регистрации

        //private readonly bio.Reader reader = new bio.Reader(); //card reader
        //private readonly brnet_GetUserId.ws_GetUserId ws = new brnet_GetUserId.ws_GetUserId(); //
        public class OneStation
        {
            public bool IsLogin;
            //public int CardCode; //1873 - номер с bio
            public string OperatorId; //26046684
            public string Name1, Name2; // Alex Su
            public DateTime LoginTime; // 2021.09.13 13:16
            public DateTime? AutoLogoutTime;// если включена функция автовыхода
            public string PointsString; // 1,7,12b            
        }

        //selected point on every station // для проверок
        private readonly Dictionary<string, int> stationPoints = new Dictionary<string, int>(); //key - точка, value - номер станции пайки

        private readonly List<OneStation> Stations = new List<OneStation>(); //здесь храним все регистрации
        private readonly List<int> cStationsLocations = new List<int>(); //здесь храним номера точек из таблицы Locations, нужно для FixedBarcode
        private readonly List<string> cStationsDescription = new List<string>(); //здесь храним описание точек из таблицы Locations, нужно для визуала

        private readonly string cEmailList;

        //for close all records from last run
        bool needToCloseOldSessions = true;

        //for dynamic msg
        readonly int timeToHideAnimate;
        private System.Timers.Timer timerHideMsg;

        const string cCaptionNoOperator = "  Оператор\nне назначен";

        readonly string cCardApiBase = "";
        readonly string cCardApiParams = "";

        int timerBlinkStep = 0;
        readonly DispatcherTimer timerBlinkMsg = new DispatcherTimer();
        public OneStation[] RegisteredStations = new OneStation[countStations];

        // Этот массив изначально пуст и наполняется при удачной регистрации
        public MainWindow()
        {
            for (int i = 0; i < countStations; i++)
            {
                RegisteredStations[i] = new OneStation();
            }
            InitializeComponent();
            string curSettingName = "";
            try
            {
                curSettingName = "UseTestDB";
                if (ConfigurationManager.AppSettings[curSettingName] == "1") cUseTestDB = true;

                curSettingName = "TimeToHideAnimateSec";
                timeToHideAnimate = int.Parse(ConfigurationManager.AppSettings[curSettingName]);
                //добавим номера станций для таблицы FixedBarcode, из таблицы Location
                for (int i = 1; i <= countStations; i++)
                {
                    curSettingName = "Station" + i + "Location";
                    cStationsLocations.Add(int.Parse(ConfigurationManager.AppSettings[curSettingName]));
                }
                //добавим номера станций для таблицы FixedBarcode, из таблицы Location
                for (int i = 1; i <= countStations; i++)
                {
                    curSettingName = "Station" + i + "Desc";
                    cStationsDescription.Add(ConfigurationManager.AppSettings[curSettingName]);
                }
                curSettingName = "AutoLogoutShiftEndEnable";
                if (ConfigurationManager.AppSettings[curSettingName] == "1") cAutoLogoutShiftEnd = true;
                curSettingName = "MaxHoursToFindNextShift";
                сMaxHoursToFindNextShift = int.Parse(ConfigurationManager.AppSettings[curSettingName]);

                curSettingName = "AutoLogoutMaxTimeEnable";
                if (ConfigurationManager.AppSettings[curSettingName] == "1") сAutoLogoutMaxTimeEnable = true;
                curSettingName = "MaxHoursToIndividAutoLogout";
                cMaxHoursToIndividAutoLogout = int.Parse(ConfigurationManager.AppSettings[curSettingName]);

                curSettingName = "email_SQLErrorList";
                cEmailList = ConfigurationManager.AppSettings[curSettingName];

                curSettingName = "SickLocation";
                cSickLocation = int.Parse(ConfigurationManager.AppSettings[curSettingName]);

                curSettingName = "CardApiBase";
                cCardApiBase = ConfigurationManager.AppSettings[curSettingName];

                curSettingName = "CardApiParams";
                cCardApiParams = ConfigurationManager.AppSettings[curSettingName];
            }
            catch (Exception ex)
            {
                string msg = "Read Config '" + curSettingName + "' error " + ex.Message + "\n App will be closed.";
                myLog.WriteLog(msg);
                MessageBox.Show(msg);
                this.Close();
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            myLog.LogEvent += MyLog_LogEvent;
            //myLog.LogEventListBox += MyLog_LogEventListBox;
            myLog.WriteLog("Start app");

            InitVariables();
            InitReader();
            InitBekoLLCDB();
            InitAutoLogoutTimer();
            InitSQL1C();
            InitSick();
            CreateGUI();
            //InitTimerRegistration();

            InitTimerHideMsg();
            ShowOperMessage("Welcome \nto new app!");

            #region title
            this.Title = "Станция регистрации пайщиков";

            //добавляем время сборки
            string appFileName1 = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
            //или //string appFileName2 = System.Reflection.Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(appFileName1))
            {
                FileInfo f = new FileInfo(appFileName1);
                this.Title += " (last build " + f.LastWriteTime.ToString() + ") started " +
                    $"{DateTime.Now}";
            }
            //

            #endregion

            if (IsTimeForNewCardMsg) ShowOperMessage("Используйте новый пропуск", MsgColors.Red);
            timerBlinkMsg.Interval = TimeSpan.FromMilliseconds(250);
            timerBlinkMsg.Tick += TimerBlinkMsg_Tick;
            StartClock();
            System.Threading.Tasks.Task.Run(() =>
            {
                GetUserBr("ping");
            });
        }



        private void InitBekoLLCDB()
        {
            string connString = ConfigurationManager.ConnectionStrings["conStrTestDB"].ToString();
            if (cUseTestDB)
            {
                connString = ConfigurationManager.ConnectionStrings["conStrTestDB"].ToString();
                gLabelSQLTest.Visibility = Visibility.Visible;
                myLog.WriteLog("Used test BekoLLCSQL db");
            }
            myBekoSql_BekoLLCSQL = new BekoSQL(connString, EmailList: cEmailList);
            myBekoSql_BekoLLCSQL.LogEvent += MyBekoSql_BekoLLCSQL_LogEvent;
            myBekoSql_BekoLLCSQL.OnConnectionChange += MyBekoSql_BekoLLCSQL_OnConnectionChange;
            myBekoSql_BekoLLCSQL.OnChangeCountInsertQueue += MyBekoSql_BekoLLCSQL_OnChangeCountInsertQueue;
        }

        private void InitSQL1C()
        {
            //подключение к БД
            myBekoSql_HRM83 = new BekoSQL(ConfigurationManager.ConnectionStrings["conStrHRM83"].ToString(), EmailList: cEmailList);
            myBekoSql_HRM83.LogEvent += MyBekoSql_HRM83_LogEvent;
            myBekoSql_HRM83.OnConnectionChange += MyBekoSql_HRM83_OnConnectionChange;
            myBekoSql_HRM83.OnChangeCountInsertQueue += MyBekoSql_HRM83_OnChangeCountInsertQueue;
        }

        private void InitVariables()
        {
            for (int i = 0; i < countStations; i++)
            {
                Stations.Add(new OneStation());
            }
        }

        private void InitSick()
        {
            string SickIp = ConfigurationManager.AppSettings["SickIP"];
            int SickPort = int.Parse(ConfigurationManager.AppSettings["SickPort"]);
            mySick = new BekoSickTCP(SickIp, SickPort);
            mySick.OnLogEvent += MySick_OnLogEvent;
            mySick.OnConnectionChange += MySick_OnConnectionChange;
            mySick.OnReadBarcode += MySick_OnReadBarcode;
            timerHideBarcode = new System.Timers.Timer(cTimeToHideBarcodeSec * 1000);
            timerHideBarcode.Elapsed += TimerHideBarcode_Elapsed;
            timerHideBarcode.AutoReset = false;
            TimerHideBarcode_Elapsed(null, null);//стереть дефолтный номер при запуске
        }

        private void TimerHideBarcode_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gEditSerial.Text = "";
                gEditSerial.Background = Brushes.White;
            });
        }

        private void InitAutoLogoutTimer()
        {
            timerToAutoShiftEndLogout = new System.Timers.Timer();
            timerToAutoShiftEndLogout.AutoReset = false;
            timerToAutoShiftEndLogout.Elapsed += TimerToAutoLogout_Elapsed;

            for (int i = 0; i < 4; i++)
            {
                timerToIndivAutoLogout[i] = new System.Timers.Timer();
                timerToIndivAutoLogout[i].AutoReset = false;
                timerToIndivAutoLogout[i].Elapsed += (s, e) => TimerToIndivAutoLogout_Elapsed(i + 1);
            }
        }

        private bool IsTimeForNewCardMsg => DateTime.Now <= new DateTime(2025, 01, 31);

        private void TimerToIndivAutoLogout_Elapsed(int station)
        {
            int i = station - 1;
            try
            {
                if (Stations[i].IsLogin)
                {
                    myLog.WriteLog("Запуск автовыхода (таймаут) со ст." + (i + 1) + " оператора " + Stations[i].OperatorId);
                    RegLogoutOperator(i + 1); //запись в БД                        
                    ClearStation(i + 1); //очистить во внутренней памяти
                }
            }
            catch (Exception ex)
            {
                myLog.WriteLog("Ошибка авторазлогина (таймаут) станции " + (i + 1).ToString() + ": " + ex.Message);
            }
            //обновим графику
            OnNumStationInProgressChange(NumStationInProgress);
        }

        private void TimerToAutoLogout_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            //здесь разлогиниваемся

            for (int i = 0; i < countStations; i++)
            {
                try
                {
                    if (Stations[i].IsLogin)
                    {
                        myLog.WriteLog("Запуск автовыхода (конец смены) со ст." + (i + 1) + " оператора " + Stations[i].OperatorId);
                        RegLogoutOperator(i + 1); //запись в БД                        
                        ClearStation(i + 1); //очистить во внутренней памяти
                    }
                }
                catch (Exception ex)
                {
                    myLog.WriteLog("Ошибка авторазлогина (конец смены) станции " + (i + 1).ToString() + ": " + ex.Message);
                }
            }
            //обновим графику
            OnNumStationInProgressChange(NumStationInProgress);
            //и заново запускаем следующий таймер разлогина
            StartAutoLogonTimer();
        }

        private void StartAutoLogonTimer()
        {
            //запустим таймер на авторазлогин
            TimeSpan spanToLogout = new TimeSpan(1, 1, 1); //без дефолтного значения не компилируется - типа не во всех ветках есть присвоение
            bool haveEndTime = false; // нашли время окончания смены
            if (cAutoLogoutShiftEnd)
            {
                //если включен автовыход в конце смены
                //в данную минуту нет смены - проверим есть ли смена в течении max logout
                //string sql = "SELECT [SHIFT_END] FROM [BekoLLCSQL].[dbo].[SHIFT_TIMELINES] "
                //                + "WHERE GETDATE()>[SHIFT_BEGIN] AND GETDATE()<[SHIFT_END] AND IS_ACTIVE = 1 AND LINE = 1";
                int i = -1;

                while (!haveEndTime && ++i < сMaxHoursToFindNextShift)
                {
                    string sql = "SELECT [SHIFT_END] FROM [BekoLLCSQL].[dbo].[SHIFT_TIMELINES] "
                            + "WHERE DATEADD(hour," + i + ", GETDATE())>[SHIFT_BEGIN] "
                            + "AND DATEADD(hour," + i + ", GETDATE())<[SHIFT_END] AND IS_ACTIVE = 1 AND LINE = 1";
                    var ans = myBekoSql_BekoLLCSQL.GetAnswer(sql);
                    //то есть мы получили корректное время конца текущей смены
                    if (ans is DateTime shiftEnd)
                    {
                        spanToLogout = shiftEnd - DateTime.Now;
                        haveEndTime = true;//закончим перебор часов для поиска времени окончания
                    }
                }
                if (!haveEndTime)
                {
                    myLog.WriteLog("Ближайшая смена через " + сMaxHoursToFindNextShift + " часа не найдена");
                    Dispatcher.Invoke((Action)delegate
                    {
                        gLabelTimeToLogout.Content = "При запуске смены не обнаружены";
                        gEditTimeToLogout.Visibility = Visibility.Collapsed;
                    });
                }
            }
            else
            {
                myLog.WriteLog("Автовыход в конце смены выключен");
                Dispatcher.Invoke((Action)delegate
                {
                    gLabelTimeToLogout.Visibility = Visibility.Collapsed;
                    gEditTimeToLogout.Visibility = Visibility.Collapsed;
                });
            }
            if (haveEndTime)
            {
                spanToLogout = spanToLogout.Add(new TimeSpan(0, 0, 1));//добавим секунду на всякий случай
                timerToAutoShiftEndLogout.Stop(); //тоже на всякий случай ;)
                timerToAutoShiftEndLogout.Interval = spanToLogout.TotalMilliseconds;
                timerToAutoShiftEndLogout.Start();
                //отобразить время разлогина:
                DateTime logoutTime = DateTime.Now.Add(spanToLogout);
                Dispatcher.Invoke((Action)delegate
                {
                    gEditTimeToLogout.Text = logoutTime.ToString("yyyy.MM.dd  HH:mm:ss");
                });
                timeToGlobalLogout = logoutTime;
            }
        }

        private void InitTimerRegistration()
        {
            timerToReadCard = new System.Timers.Timer(1000);
            timerToReadCard.Elapsed += TimerToReadCard_Elapsed;
        }

        private string RegNewOperator(OneStation curStation, int numStation)
        {
            try
            {
                if (numStation < 1 || numStation > countStations) return $"numStation (1..{countStations}) =" + numStation;
                int stNum = cStationsLocations[numStation - 1];
                string sql1 = "INSERT INTO [dbo].[OPERATOR_LOGIN]"
                            + "([OPERATOR_ID],[LINE],[STATION],[LOGIN_TIME],[WELDING_POINTS])  "
                            + "VALUES ('" + curStation.OperatorId + "'," + cLineNumber + "," + stNum + ", GETDATE(),'" + curStation.PointsString + "')";

                string SQLResult = myBekoSql_BekoLLCSQL.ExecuteNow(sql1);
                if (SQLResult == "1") return ""; //всё ok, можем продолжать
                else return SQLResult;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private void RegLogoutOperator(int numStation)
        {
            try
            {
                if (numStation < 1 || numStation > countStations)
                {
                    myLog.WriteLog($"RegLogoutOperator : numStation (1..{countStations}) =" + numStation);
                }
                else
                {
                    int stNum = cStationsLocations[numStation - 1];
                    string sql1 = "UPDATE [dbo].[OPERATOR_LOGIN] "
                        + "SET [LOGOUT_TIME] = GETDATE() "
                        + "WHERE [LINE]=" + cLineNumber + " and [STATION]=" + stNum + " and [LOGOUT_TIME] IS null";

                    string sqlResult = myBekoSql_BekoLLCSQL.ExecuteNow(sql1);
                    if (sqlResult == "1")
                    {
                        ShowOperMessage("Оператор " + Stations[numStation - 1].OperatorId + " успешно вышел со ст." + numStation);
                    }
                    else
                    {
                        ShowOperMessage("Ошибка выхода из системы\nобратитесь в ИТ отдел");

                        myLog.WriteLog("Ошибка выхода из системы со ст." + numStation + ". sqlResult=" + sqlResult);
                    }
                }
            }
            catch (Exception ex)
            {
                myLog.WriteLog("Ошибка выхода из системы со ст." + numStation + ". ex.message=" + ex.Message);
            }
        }

        private void MySick_OnReadBarcode(string Barcode)
        {
            timerHideBarcode.Stop();
            Dispatcher.Invoke((Action)delegate
            {
                gEditSerial.Text = Barcode;
            });
            timerHideBarcode.Start();
            //запишем в fixed barcode
            if (BekoBarcode.Barcode22IsOk(Barcode))
            {
                Dispatcher.Invoke((Action)delegate
                {
                    gEditSerial.Background = Brushes.LightGreen;
                });
                string product = Barcode.Substring(0, 10);
                string serial = Barcode.Substring(10);
                string sql = "INSERT INTO [dbo].[FIXEDBARCODE] "
                + "([PRODUCT],[SERIAL],[LOCATION],[TIME],[BACKUP]) "
                + "VALUES ('" + product + "','" + serial + "'," + cSickLocation + ", GETDATE(),'0')";
                string result = myBekoSql_BekoLLCSQL.ExecuteNow(sql);
                if (result == "1")
                {
                    myLog.WriteLog("Баркод " + Barcode + " успешно добавлен в [FIXEDBARCODE] с [LOCATION]=" + cSickLocation);
                }
                else
                {
                    myLog.WriteLog("Добавление " + Barcode + " в [FIXEDBARCODE] с [LOCATION] = " + cSickLocation + " завершилось сообщением " + result);
                }
            }
            else
            {
                Dispatcher.Invoke((Action)delegate
                {
                    gEditSerial.Background = Brushes.LightPink;
                });
                myLog.WriteLog("На [LOCATION] = " + cSickLocation + " прочитан некорректный баркод: " + Barcode);
            }

        }

        private void MySick_OnConnectionChange(bool isConnected)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gLabelSick.Foreground = isConnected ? Brushes.Green : Brushes.Red;
            });
        }

        private void MySick_OnLogEvent(string msg)
        {
            myLog.WriteLog("Sick: " + msg);
        }

        private void CloseOldRecords()
        {
            //разлогиним всех, кто подвис с прошлых запусков
            myLog.WriteLog("Проверка незакрытых логинов при запуске приложения...");
            for (int i = 1; i <= countStations; i++)
            {


                int stNum = cStationsLocations[i - 1];
                //first variant
                //string sql = "UPDATE [dbo].[OPERATOR_LOGIN] "
                //    + "SET [LOGOUT_TIME] = if DATEDIFF(hour,[LOGIN_TIME],GETDATE()) > " + cMaxHoursToAutoLogout
                //    + " DATEADD(hour, " + cMaxHoursToAutoLogout + " ,[LOGIN_TIME]) "
                //    + "ELSE GETDATE()"
                //    + "WHERE [STATION]=" + stNum + " and [LOGOUT_TIME] IS null";

                //совсем давние
                string sql1 = "UPDATE [dbo].[OPERATOR_LOGIN] "
                + "SET [LOGOUT_TIME] = DATEADD(hour, " + cMaxHoursToIndividAutoLogout + " ,[LOGIN_TIME]) "
                + "WHERE [LINE]=" + cLineNumber + " and  [STATION]=" + stNum + " and [LOGOUT_TIME] IS null "
                + "AND DATEDIFF(hour,[LOGIN_TIME],GETDATE()) >= " + cMaxHoursToIndividAutoLogout;

                string result = myBekoSql_BekoLLCSQL.ExecuteNow(sql1);
                if (int.TryParse(result, out int count))
                {
                    if (count == 0) myLog.WriteLog("Ст. " + i + ": незакрытых устаревших записей нет");
                    if (count > 0) myLog.WriteLog("Ст. " + i + ": закрыто " + count + " устаревших записей");
                    if (count < 0) myLog.WriteLog("Ст. " + i + ": вернулся ответ " + count + " устаревших записей");
                }
                else
                {
                    myLog.WriteLog("Ошибка закрытия устаревших записей ст." + i + ": " + result);
                }

                //недавние
                string sql2 = "UPDATE [dbo].[OPERATOR_LOGIN] "
                + "SET [LOGOUT_TIME] = GETDATE() "
                + "WHERE [LINE]=" + cLineNumber + " and [STATION]=" + stNum + " and [LOGOUT_TIME] IS null "
                + "AND DATEDIFF(hour,[LOGIN_TIME],GETDATE()) < " + cMaxHoursToIndividAutoLogout;

                result = myBekoSql_BekoLLCSQL.ExecuteNow(sql2);
                if (int.TryParse(result, out count))
                {
                    if (count == 0) myLog.WriteLog("Ст. " + i + ": незакрытых недавних записей нет");
                    if (count > 0) myLog.WriteLog("Ст. " + i + ": закрыто " + count + " недавних записей");
                    if (count < 0) myLog.WriteLog("Ст. " + i + ": вернулся ответ " + count + " недавних записей");
                }
                else
                {
                    myLog.WriteLog("Ошибка закрытия недавних записей ст." + i + ": " + result);
                }
            }
        }

        private void MyBekoSql_BekoLLCSQL_OnChangeCountInsertQueue(int count)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gLabelSQLMain.Content = count > 0 ? "SQL" : "SQL (" + count + ")";
            });
        }

        private void MyBekoSql_BekoLLCSQL_OnConnectionChange(bool isConnectedNow)
        {
            if (needToCloseOldSessions && isConnectedNow)
            {
                needToCloseOldSessions = false;
                CloseOldRecords();
                StartAutoLogonTimer(); //найдем время ближайшего разлогина
            }
            Dispatcher.Invoke((Action)delegate
            {
                gLabelSQLMain.Foreground = isConnectedNow ? Brushes.Green : Brushes.Red;
            });
        }

        private void MyBekoSql_BekoLLCSQL_LogEvent(string msg)
        {
            myLog.WriteLog("SQL: " + msg);
        }



        private void TimerToReadCard_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            timeToReadCardDec--;
            if (timeToReadCardDec < 0)
            {
                timerToReadCard.Stop();
                NumStationInProgress = 0;
            }
            else
            {
                //здесь выводим обратный отсчет
                try
                {
                    Dispatcher.Invoke((Action)delegate
                    {
                        gBtnInPoints[NumStationInProgress - 1].Content = "Отсканируйте карту\n\nотмена через " + timeToReadCardDec + " сек";
                    });
                }
                catch (Exception ex)
                {
                    myLog.WriteLog("Ошибка обновления обратного таймера при выбранной станции " + NumStationInProgress + " error: " + ex.Message);
                }
            }

        }

        private void MyBekoSql_HRM83_OnChangeCountInsertQueue(int count)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gLabelSQL1C.Content = count > 0 ? "SQL" : "SQL (" + count + ")";
            });
        }

        private void MyBekoSql_HRM83_OnConnectionChange(bool isConnectedNow)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gLabelSQL1C.Foreground = isConnectedNow ? Brushes.Green : Brushes.Red;
            });
        }

        private void MyBekoSql_HRM83_LogEvent(string msg)
        {
            myLog.WriteLog("SQL 1C: " + msg);
        }

        private void MyLog_LogEvent(string msg)
        {
            Dispatcher.Invoke((Action)delegate
            {
                gListBoxLog.Items.Insert(0, msg);
                if (gListBoxLog.Items.Count > 50) gListBoxLog.Items.RemoveAt(gListBoxLog.Items.Count - 1);
            });
        }

        private void OnNumStationInProgressChange(int newValue)
        {
            timeToReadCardDec = 15;
            Dispatcher.Invoke((Action)delegate
            {
                for (int i = 0; i < countStations; i++)
                {
                    if (newValue - 1 == i)
                    {
                        gBtnInPoints[i].Background = Brushes.Gold;
                    }
                    else
                    {
                        gBtnInPoints[i].Background = Stations[i].IsLogin ? Brushes.Green : Brushes.Red;
                        gBtnInPoints[i].HorizontalContentAlignment = Stations[i].IsLogin ? HorizontalAlignment.Left : HorizontalAlignment.Center;
                        gBtnInPoints[i].IsEnabled = !Stations[i].IsLogin;
                        gBtnOutPoints[i].Visibility = Stations[i].IsLogin ? Visibility.Visible : Visibility.Collapsed;
                        if (!Stations[i].IsLogin) gBtnInPoints[i].Content = cCaptionNoOperator;
                    }
                }
            });

        }

        private void CreateGUI()
        {
            //init 6 points

            for (int i = 0; i < countStations; i++)
            {
                Label newLabel = new Label
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    FontSize = 25,
                    //Content = "Станция пайки № " + (i + 1)
                    Content = cStationsDescription[i],
                };
                Grid.SetColumn(newLabel, countStations - i - 1);
                gGrigBtns.Children.Add(newLabel);

                gBtnInPoints[i] = new Button
                {
                    Tag = (i + 1).ToString(),
                    Margin = new Thickness(7, 0, 7, 0), //(20, 0, 20, 0)
                    Background = Brushes.Red,
                    Style = (Style)this.FindResource("MyButtonStyle"),//don't change background on mouse over
                    FontSize = 20,//23,
                    Foreground = Brushes.White,
                    Content = cCaptionNoOperator
                };
                gBtnInPoints[i].Name = "gBtnInPoint" + gBtnInPoints[i].Tag.ToString();
                gBtnInPoints[i].Click += gBtnInPoints_Click;
                Grid.SetRow(gBtnInPoints[i], 1);
                Grid.SetColumn(gBtnInPoints[i], countStations - i - 1);
                gGrigBtns.Children.Add(gBtnInPoints[i]);

                gBtnOutPoints[i] = new Button
                {
                    Tag = (i + 1).ToString(),
                    Margin = new Thickness(40, 5, 40, 0),
                    VerticalAlignment = VerticalAlignment.Stretch,
                    FontSize = 16,
                    Content = "Выход",
                    Visibility = Visibility.Collapsed
                };
                gBtnOutPoints[i].Name = "gBtnOutPoint" + gBtnOutPoints[i].Tag.ToString();
                gBtnOutPoints[i].Click += gBtnOutPoints_Click;
                Grid.SetRow(gBtnOutPoints[i], 2);
                Grid.SetColumn(gBtnOutPoints[i], countStations - i - 1);
                gGrigBtns.Children.Add(gBtnOutPoints[i]);
            }
        }

        private void InitReader()
        {

            string comport = ConfigurationManager.AppSettings["ComPort"];
            if (Environment.UserName.Contains("26046684")) comport = "COM7";
            if (Environment.UserName.Contains("C0700720")) comport = "COM3";
            hidReader = new HidComReader.Reader(comport);
            hidReader.CardNumberReceived += Reader_DataReceived;
        }

        string GetUserBr(string cardNo)
        {

            myLog.WriteLog($"GetUserBr HttpClient cardNo='{cardNo}', " +
                $"cCardApiBase='{cCardApiBase + cCardApiParams}'");
            HttpClient httpClient = new HttpClient()
            {
                BaseAddress = new Uri(cCardApiBase),
            };
            var response = httpClient.GetAsync($"{cCardApiParams}{cardNo}").GetAwaiter().GetResult();
            if (response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                //табельный номер
                string tn = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                //myLog.WriteLog("GetUserBr step 3");
                return tn;
            }
            myLog.WriteLog($"Ошибка обрщения к API CardUserBr: response.StatusCode='{response.StatusCode}'");
            throw new Exception("Нет ответа от API, смотри предыдущее сообщение в логах.");
        }

        void Reader_DataReceived(string cardNo)
        {
            myLog.WriteLog($"Отсканирована карта: '{cardNo}'");
            timerToReadCard.Stop();
            //у нас есть номер карты, теперь получим табельный
            if (NumStationInProgress >= 1 && NumStationInProgress <= 4)
            {
                //ShowMessage("Получаем табельный номер (ccure)");
                //string ScannedUserId = ws.GetPersonnelNumber((int)CardCode);
                ShowOperMessage("Получаем табельный номер");

                string scannedUserId = "";
                try
                {
                    scannedUserId = GetUserBr(cardNo);
                }
                catch (Exception ex)
                {
                    myLog.WriteLog($"Не удалось получить табельный номер по пропуску '{cardNo}': {ex.Message}");
                    ShowOperMessage("Не удалось получить табельный номер, смотри логи.");
                    return;
                }
                if (scannedUserId.Length != 8)
                {
                    myLog.WriteLog($"Ответ от API: '{scannedUserId}'");
                    string msg = "Не удалось получить табельный номер по данному пропуску.";
                    ShowOperMessage(msg, MsgColors.Red);
                    if (IsTimeForNewCardMsg)
                    {
                        msg += "\nПопробуйте другой пропуск.";
                        ShowOperMessage(msg, MsgColors.Red, isBlink: true);
                    }

                    return;
                }
                myLog.WriteLog($"По номеру карты '{cardNo}' получили табельный '{scannedUserId}'");
                bool alreadyHave = false;
                int numConflictStation = 0;
                for (int i = 0; i < countStations; i++)
                {
                    if (Stations[i].OperatorId == scannedUserId)
                    {
                        alreadyHave = true;
                        numConflictStation = i + 1;
                    }
                }
                if (alreadyHave)
                {
                    ShowOperMessage("Оператор " + scannedUserId + " уже назначен на станцию " + numConflictStation);
                    if (NumStationInProgress >= 1 && NumStationInProgress <= countStations) timerToReadCard.Start();
                    return;
                }
                stationInProgress.OperatorId = scannedUserId;
                //по табельному получим остальные данные 
                ShowOperMessage("Получаем ФИО по табельтному (1С)");
                string fullUserName = GetFullName1С(scannedUserId);
                string[] splitNameArr = fullUserName.Split(' ');
                if (splitNameArr != null && splitNameArr.Length >= 2)
                {
                    stationInProgress.Name1 = splitNameArr[0];
                    stationInProgress.Name2 = splitNameArr[1];
                }
                else
                {
                    ShowOperMessage("Для табельного " + scannedUserId + "нет данных по ФИО из 1С");
                }
                Dispatcher.Invoke(() =>
                {
                    GetPoints();//по табельному всё - переходим к заполнению точек
                });

            }
            else
            {
                ShowOperMessage("Выберите станцию пайки");
            }
        }

        private void GetPoints()
        {
            if (!(NumStationInProgress >= 1 && NumStationInProgress <= countStations))
            {
                myLog.WriteLog("В GetPoints ошибка numStationInProgress = " + NumStationInProgress);
                return;
            }

            Button curBtn = gBtnInPoints[NumStationInProgress - 1];

            //PointsWindow pw = new PointsWindow();
            // определяем тип окна в зависимости от названия кнопки
            bool isLockring = curBtn.Content.ToString().Contains("Локринг");
            var pointsWindowType = isLockring ? typeof(LockringPointsWindow) : typeof(PointsWindow);
            dynamic pw = Activator.CreateInstance(pointsWindowType); // динамическое создание окна нужного типа
            pw.Owner = this;
            if (!int.TryParse(curBtn.Tag.ToString(), out int StationNumber)) // pw.StationNumber
            {
                MessageBox.Show("Ошибка работы обработки номера станции.");
                myLog.WriteLog("Ошибка работы обработки номера станции. curBtn.Tag = " + (string)curBtn.Tag);
            }


            pw.StationPoints = stationPoints;
            pw.OperatorId = stationInProgress.OperatorId;
            if (pw.ShowDialog() == true)
            {
                stationInProgress.IsLogin = true;
                stationInProgress.LoginTime = DateTime.Now;
                stationInProgress.PointsString = GetStringListPoints(pw.StationNumber, pw.StationPoints);
                timerToIndivAutoLogout[NumStationInProgress - 1].Stop();

                if (сAutoLogoutMaxTimeEnable)
                {
                    if (timeToGlobalLogout != null)
                        stationInProgress.AutoLogoutTime = timeToGlobalLogout < DateTime.Now.AddHours(cMaxHoursToIndividAutoLogout)
                            ? timeToGlobalLogout
                            : DateTime.Now.AddHours(cMaxHoursToIndividAutoLogout);
                    else stationInProgress.AutoLogoutTime = DateTime.Now.AddHours(cMaxHoursToIndividAutoLogout);
                }
                else stationInProgress.AutoLogoutTime = timeToGlobalLogout;

                if (timeToGlobalLogout != stationInProgress.AutoLogoutTime)
                {
                    timerToIndivAutoLogout[NumStationInProgress - 1].Interval = ((DateTime)stationInProgress.AutoLogoutTime - DateTime.Now).TotalMilliseconds;
                    timerToIndivAutoLogout[NumStationInProgress - 1].Start();
                }

                string sqlResult = RegNewOperator(stationInProgress, NumStationInProgress);
                if (sqlResult != "")
                {
                    ShowOperMessage("Ошибка работы с БД\nПовторите позже или обратитесь в ИТ отдел");
                    myLog.WriteLog("SQL ошибка регистрации: " + sqlResult);
                }
                else
                {
                    //если всё успешно записалось в БД, сохраним это и в приложении                    
                    curBtn.Content = stationInProgress.OperatorId + "\n" + stationInProgress.Name1 + "\n" + stationInProgress.Name2 + "\n\n";
                    curBtn.Content += "Точки: " + stationInProgress.PointsString + "\n";
                    curBtn.Content += "Вход: " + stationInProgress.LoginTime.ToString("HH:mm") + "\n";
                    //string autoLogoutTimeShort = stationInProgress.AutoLogoutTime != null ? ((DateTime)stationInProgress.AutoLogoutTime).ToString("HH:mm") : "нет";
                    string autoLogoutTimeLong = stationInProgress.AutoLogoutTime != null ? ((DateTime)stationInProgress.AutoLogoutTime).ToString("yyyy.MM.dd HH:mm") : "нет";
                    //curBtn.Content += "Автовыход: " + autoLogoutTimeShort;
                    curBtn.IsEnabled = false;

                    //curBtn.Background = Brushes.Green;
                    //сохраняем во внутреннюю память
                    Stations[NumStationInProgress - 1] = stationInProgress;
                    ShowOperMessage("На станции " + pw.StationNumber + " успешно зарегистрирован " + pw.OperatorId); //сотрем старые сообщения
                    myLog.WriteLog("Успешный логин. Станция " + NumStationInProgress + ", точки " + stationInProgress.PointsString +
                        ", ID " + stationInProgress.OperatorId + ", " + stationInProgress.Name1 + " " + stationInProgress.Name2 + ", автовыход: " + autoLogoutTimeLong);
                }
            }
            else
            {
                //очищаем все точки с этой станции
                ClearStation(NumStationInProgress);
                ShowOperMessage("Регистрация на станции " + pw.StationNumber + " отменена");
            }
            stationInProgress = new OneStation();
            NumStationInProgress = 0; //обнулим текущую выбранную станцию
        }

        private string GetFullName1С(string userId)
        {
            string userName = "";

            string SQLQuery = "  SELECT [FIO] FROM [dbo].[Transport_EMPL] WHERE SUBSTRING([P_NO],3,6) = '" + userId.Substring(2, 6) + "'";
            object ans = myBekoSql_HRM83.GetAnswer(SQLQuery);

            if (ans == null) { myLog.WriteLog("Error. Answer from -" + SQLQuery + "- is error"); }
            else { userName = ans.ToString(); }

            return userName;
        }

        private void InitTimerHideMsg()
        {
            //таймер для скрытия сообщений           
            timerHideMsg = new System.Timers.Timer(timeToHideAnimate * 1000);
            timerHideMsg.AutoReset = false;
            timerHideMsg.Elapsed += TimerHideMsg_Elapsed;
            TimerHideMsg_Elapsed(null, null);//clear field on start app
        }

        enum MsgColors { Blue, Red }
        private void ShowOperMessage(string msg,
            MsgColors color = MsgColors.Blue, bool isBlink = false)
        {
            timerHideMsg.Stop();
            timerBlinkMsg.Stop();

            Dispatcher.Invoke(() =>
            {
                Brush foregroundMsg = Brushes.Blue;
                if (color == MsgColors.Red) foregroundMsg = Brushes.Red;
                gTextBoxMsg.Text = msg;
                gTextBoxMsg.Foreground = foregroundMsg;
            });
            if (isBlink) timerBlinkMsg.Start();
            timerHideMsg.Start();
            myLog.WriteLog("GUI: " + msg);
        }

        private void TimerBlinkMsg_Tick(object sender, EventArgs e)
        {
            if (timerBlinkStep++ >= 3) timerBlinkStep = 0;
            if (gTextBoxMsg.Visibility == Visibility.Visible && timerBlinkStep == 2)
            {
                gTextBoxMsg.Visibility = Visibility.Collapsed;
            }
            else
            {
                gTextBoxMsg.Visibility = Visibility.Visible;
            }
        }

        private void TimerHideMsg_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            timerBlinkMsg.Stop();
            Dispatcher.Invoke(() =>
            {
                gTextBoxMsg.Text = "";
                gTextBoxMsg.Visibility = Visibility.Visible;
            });
        }
        /*
        private void gBtnInPoints_Click(object sender, RoutedEventArgs e)
        {
            Button curBtn = sender as Button;
            try
            {
                int newStationNumber = 0;
                newStationNumber = int.Parse(curBtn.Tag.ToString());
                if (newStationNumber != NumStationInProgress)
                {
                    NumStationInProgress = newStationNumber;
                    ///////////timerToReadCard.Start();
                    string msg = "Отсканируйте карту (станция " + cStationsDescription[NumStationInProgress - 1] + ")";
                    bool isLockringStation = IsLockringStation(newStationNumber);
                    if (isLockringStation)
                        OpenLockringPointsWindowWithFakeUser(newStationNumber);
                    else
                        OpenPointsWindowWithFakeUser(newStationNumber);
                    //////if (IsTimeForNewCardMsg)
                    ////////{
                    //////    ShowOperMessage(msg + "\nИспользуйте новый пропуск", MsgColors.Red);
                    //////}
                    /////////else
                    /////////{
                    //////    ShowOperMessage(msg);
                    ////////}
                }
                else
                {
                    ////////timerToReadCard.Stop();
                    Thread.Sleep(100);
                    NumStationInProgress = 0;
                    ShowOperMessage("Регистрация отменена");
                }
            }
            catch (Exception ex)
            {
                myLog.WriteLog("Ошибка при нажатии на кнопку станции " + curBtn.Name + " Error: " + ex.Message);
            }
        }*/

        private bool IsLockringStation(int stationNumber)
        {
            // Определение типа станции на основании описания станций из конфигурационного файла
            return cStationsDescription[stationNumber - 1].Contains("Локринг");
        }

        private void ClearStation(int numSt)
        {
            //очистим хранилище точек (проверка на пересечение)
            List<string> listToRemove = new List<string>();
            foreach (var point in stationPoints)
            {
                if (point.Value == numSt) listToRemove.Add(point.Key);
            }
            foreach (string key in listToRemove)
            {
                stationPoints.Remove(key);
            }
            //очистим данные об операторе
            if (numSt >= 1 && numSt <= countStations) Stations[numSt - 1] = new OneStation();
            else myLog.WriteLog("ClearStation error numSt=" + numSt);
        }

        /*private void gBtnOutPoints_Click(object sender, RoutedEventArgs e)
        {
            Button curBtn = sender as Button;
            int numSt = int.Parse(curBtn.Tag.ToString());

            ConfirmWindow cw = new ConfirmWindow
            {
                StationNumber = numSt,
                Owner = this
            };
            if (cw.ShowDialog() == true)
            {
                RegLogoutOperator(numSt);
                ClearStation(numSt);
                NumStationInProgress = 0; //здесь и очистим всю графику
            }
        }*/

        private void StartClock()
        {
            System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = new TimeSpan(0, 0, 1);
            timer.IsEnabled = true;
            timer.Tick += (o, e) => { gTime.Content = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"); };
            timer.Start();
        }
        private void Window_Closed(object sender, EventArgs e)
        {
            myLog.WriteLog("Close app");
        }

        private void gBtnTest_Click(object sender, RoutedEventArgs e)
        {
            GetUserBr("3623583395");
        }

        #region pointSort
        private class MyComparer : IComparer<string>
        {
            private readonly Regex regex = new Regex(@"(\d+)([a-z]?)");
            public int Compare(string x, string y)
            {
                Match m1 = regex.Match(x);
                Match m2 = regex.Match(y);
                int a = int.Parse(m1.Groups[1].Value);
                int b = int.Parse(m2.Groups[1].Value);
                if (a < b)
                    return -1;
                if (a > b)
                    return 1;
                return string.Compare(m1.Groups[2].Value, m2.Groups[2].Value);
            }
        }

        static public string GetStringListPoints(int stationNumber, Dictionary<string, int> stationPoints)
        {
            List<string> listPoints = new List<string>();
            foreach (var point in stationPoints)
            {
                if (point.Value == stationNumber) listPoints.Add(point.Key);
            }
            listPoints.Sort(new MyComparer());
            return String.Join(",", listPoints.ToArray());
        }
        #endregion

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            myLog.WriteLog("app closing...");
            for (int i = 0; i < countStations; i++)
            {
                if (Stations[i].IsLogin)
                {
                    myLog.WriteLog("Try to logout station " + (i + 1));
                    TimerToIndivAutoLogout_Elapsed(i + 1);
                }
            }
        }
        public Dictionary<string, int> GlobalStationPoints = new Dictionary<string, int>();
        private void OpenLockringPointsWindowWithFakeUser(int stationNumber)
        {
            var fakeUserData = new { OperatorId = "FAKE_OPERATOR_ID", FullName = "Фейк оператор" };

            var emptyStationPoints = new Dictionary<string, int>();

            LockringPointsWindow lockringPointsWindow = new LockringPointsWindow()
            {
                StationNumber = stationNumber,
                OperatorId = fakeUserData.OperatorId,
                StationPoints = emptyStationPoints
            };

            // Присваиваем владельцу текущего окна и подписываемся на событие завершения операции
            lockringPointsWindow.Owner = this;
            lockringPointsWindow.SaveOperationCompleted += OnLockringPointsSaved;

            lockringPointsWindow.ShowDialog();

            if (lockringPointsWindow.DialogResult == true)
            {
                stationInProgress.IsLogin = true;
                stationInProgress.LoginTime = DateTime.Now;
                stationInProgress.PointsString = GetStringListPoints(stationNumber, GlobalStationPoints);
                gBtnInPoints[stationNumber - 1].Content = $"Станция №{stationNumber}\n{fakeUserData.FullName}\nТочки: {stationInProgress.PointsString}";
                gBtnInPoints[stationNumber - 1].Background = Brushes.Green;
                gBtnOutPoints[stationNumber - 1].Visibility = Visibility.Visible;
            }
            else
            {
                // Если нажали "Отмена", возвращаем станцию в свободное состояние
                ResetStation(stationNumber);
            }
        }

        // Обработчик события, сохраняющий данные
        private void OnLockringPointsSaved(bool? dialogResult, Dictionary<string, int> selectedPoints)
        {
            if (dialogResult.HasValue && dialogResult.Value)
            {
                // Обновляем общий словарь точек для станции
                foreach (var point in selectedPoints)
                {
                    if (!GlobalStationPoints.ContainsKey(point.Key))
                    {
                        GlobalStationPoints.Add(point.Key, point.Value);
                    }
                }
            }
        }

        private void OpenPointsWindowWithFakeUser(int stationNumber)
        {
            var fakeUserData = new
            {
                OperatorId = "FAKE_OPERATOR_ID",
                FullName = "Фейк оператор"
            };

            var emptyStationPoints = new Dictionary<string, int>();

            PointsWindow pointsWindow = new PointsWindow()
            {
                StationNumber = stationNumber,
                OperatorId = fakeUserData.OperatorId,
                StationPoints = emptyStationPoints
            };

            pointsWindow.Owner = this;
            pointsWindow.ShowDialog();

            if (pointsWindow.DialogResult == true)
            {
                stationInProgress.IsLogin = true;
                stationInProgress.LoginTime = DateTime.Now;
                stationInProgress.PointsString = GetStringListPoints(stationNumber, GlobalStationPoints);
                gBtnInPoints[stationNumber - 1].Content = $"Станция №{stationNumber}\n{fakeUserData.FullName}\nТочки: {stationInProgress.PointsString}";
                gBtnInPoints[stationNumber - 1].Background = Brushes.Green;
                gBtnOutPoints[stationNumber - 1].Visibility = Visibility.Visible;
            }
            else
            {
                // Если нажали "Отмена", вернём станцию в свободное состояние
                ResetStation(stationNumber);
            }
        }

        private void ResetStation(int stationNumber)
        {
            // Вернуть кнопку регистрации в исходное состояние
            gBtnInPoints[stationNumber - 1].Content = cCaptionNoOperator;
            gBtnInPoints[stationNumber - 1].Background = Brushes.Red;
            gBtnOutPoints[stationNumber - 1].Visibility = Visibility.Collapsed;

            // Очистить информацию о регистрации
            Stations[stationNumber - 1].IsLogin = false;       // <- теперь точно устанавливаем статус незанятости
            Stations[stationNumber - 1].OperatorId = "";
            Stations[stationNumber - 1].PointsString = "";
            Stations[stationNumber - 1].LoginTime = default(DateTime);

            // Дополнительно удаляем привязанные точки
            RemovePointsForStation(stationNumber);           // этот метод уже работает верно
        }

        // Вспомогательная функция для удаления информации о пунктах подключения для заданной станции
        private void RemovePointsForStation(int stationNumber)
        {
            List<string> keysToRemove = new List<string>();
            foreach (var point in GlobalStationPoints.Where(p => p.Value == stationNumber))
            {
                keysToRemove.Add(point.Key);
            }
            foreach (var key in keysToRemove)
            {
                GlobalStationPoints.Remove(key);
            }
        }

        private void gBtnOutPoints_Click(object sender, RoutedEventArgs e)
        {
            Button curBtn = sender as Button;
            int numSt = int.Parse(curBtn.Tag.ToString());

            ConfirmWindow cw = new ConfirmWindow
            {
                StationNumber = numSt,
                Owner = this
            };
            if (cw.ShowDialog() == true)
            {
                ResetStation(numSt); // Правильно сбрасываем состояние станции
            }
        }

        // Добавляем глобальную переменную, отслеживающую список активных станций
        private HashSet<int> ActiveStations = new HashSet<int>();

        private void gBtnInPoints_Click(object sender, RoutedEventArgs e)
        {
            Button curBtn = sender as Button;
            try
            {
                int newStationNumber = int.Parse(curBtn.Tag.ToString());

                // Проверка состояния станции непосредственно по объекту StationInfo
                if ((curBtn.Background as SolidColorBrush)?.Color == Colors.Green)
                {
                    ShowOperMessage("Эта станция уже занята! Используйте кнопку 'Выход', чтобы освободить её.");
                    return;
                }

                // Начинаем процесс регистрации на новой станции
                RegisterOnStation(newStationNumber);
            }
            catch (Exception ex)
            {
                myLog.WriteLog("Ошибка при нажатии на кнопку станции " + curBtn.Name + " Error: " + ex.Message);
            }
        }

        // Метод регистрации на станции
        private void RegisterOnStation(int stationNumber)
        {
            // Регистрация нового оператора на выбранной станции
            var fakeUserData = new
            {
                OperatorId = "FAKE_OPERATOR_ID",
                FullName = "Фейк оператор"
            };

            var emptyStationPoints = new Dictionary<string, int>();

            // Определяем тип окна регистрации точек
            bool isLockringStation = IsLockringStation(stationNumber);
            if (isLockringStation)
                OpenLockringPointsWindowWithFakeUser(stationNumber);
            else
                OpenPointsWindowWithFakeUser(stationNumber);

            // Установка флага занятости после успешной регистрации
            Stations[stationNumber - 1].IsLogin = true;
        }
    }
}