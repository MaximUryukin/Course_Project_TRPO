using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WeldingOpLogin
{
    class BekoSickTCP
    {
        //поля
        private const int timeToReconnect = 5000; //ms для таймера проверки соединения
        private TcpClient tcpClient;
        private NetworkStream nStream;
        private string remoteIp;
        private int remotePort;

        private bool nowConnecting = false; //не начинаем новое подключение, если не завершили прошлое
        private bool nowReading = false; //не начинаем новое чтение, если не завершили прошлое

        private System.Threading.Timer timerRead;
        private System.Threading.Timer timerReConnect;

        public readonly bool isBarcode22Mode; //true - будем читать только 22 символа баркода. false - выдавать порции информации от символа начала, до символа конца 

        //свойства
        public bool IsConnected { get; private set; }

        public int Status { get; }
        public int Period { get; set; } = 1000; //ms

        //события
        public delegate void delegHandlerNoParam();
        public delegate void delegHandlerBoolConn(bool isConnected);
        public delegate void delegHandlerBarCode(string Barcode);
        public delegate void delegHandlerStr(string msg);
        public event delegHandlerBoolConn OnConnectionChange;
        public event delegHandlerBarCode OnReadBarcode;
        public event delegHandlerStr OnLogEvent;


        public BekoSickTCP(string RemoteIp, int RemotePort, bool useModeBarcode22 = true)
        {
            remoteIp = RemoteIp;
            remotePort = RemotePort;
            isBarcode22Mode = useModeBarcode22;
            tcpClient = new TcpClient();
            timerRead = new Timer(new TimerCallback(timerRead_Tick), null, 0, Period);
            timerReConnect = new Timer(new TimerCallback(timerReConnect_Tick), null, 0, timeToReconnect);

        }

        private void timerReConnect_Tick(object state)
        {
            if (tcpClient.Client != null && tcpClient.Connected)
            {
                byte[] tmp = new byte[] { 0 };
                try { tcpClient.Client.Send(tmp, 1, 0); } catch { } //эта строчка для принудительной проверки состояния соединения
            }
            if (tcpClient.Connected != IsConnected)
            {
                //сменился статус соединения
                IsConnected = tcpClient.Connected;
                OnStatusChanged();

            }

            if (tcpClient.Connected) return;

            if (nowConnecting) return;
            lock (this)
            {
                nowConnecting = true;
                try
                {
                    //try { tcpClient.Close(); } catch { }
                    tcpClient = new TcpClient(); //для пересоздания сокета
                    tcpClient.Connect(remoteIp, remotePort);
                    if (tcpClient.Connected != IsConnected)
                    {
                        IsConnected = tcpClient.Connected;
                        OnStatusChanged(); //для отсылки событий за пределы класса
                    }
                    nStream = tcpClient.GetStream();
                }
                catch (Exception ex)
                {
                    //здесь будет обработка ошибок при подключении
                    OnLogEvent?.Invoke("Ошибка при соединении со сканером " + remoteIp + ":" + remotePort + " -> " + ex.Message);
                }
                nowConnecting = false;
            }
        }

        ~BekoSickTCP()
        {
            try { tcpClient?.Close(); } catch { }
            try { nStream?.Close(); } catch { }
            try { timerRead?.Dispose(); } catch { }
        }

        private void timerRead_Tick(object sender)
        {
            if (nowReading) return;
            lock (this) nowReading = true;
            if (tcpClient.Client != null && tcpClient.Connected)
            {
                try
                {
                    if (isBarcode22Mode)
                    {
                        //читаем строго порциями по 22 символа (24, если учитывать символы начала и конца сообщения)
                        byte[] dataBarcode22 = new byte[24]; //22 символа сам баркод, плюс он обрамлен символами \u0002 и \u0003 - символы начала и конца текста в консоли
                        int countBytes = 0;

                        if (nStream != null && nStream.DataAvailable)
                        {
                            countBytes = nStream.Read(dataBarcode22, 0, dataBarcode22.Length);
                            string response = Encoding.UTF8.GetString(dataBarcode22, 0, countBytes);
                            response = response.Replace("\u0002", "").Replace("\u0003", ""); //убираем символы начала и конца строки
                            OnLogEvent?.Invoke("Read: " + response);
                            OnReadBarcode?.Invoke(response);
                        }
                    }
                    else
                    {
                        //попробуем читать по одному байту
                        int curByte = 0;
                        byte[] dataBarcodeCustom = new byte[255]; //будем считать, что длиннее баркода у нас не будет ))
                        int countBytes = 0;                        //проверим вообще наличие данных в потоке
                        if (nStream != null && nStream.DataAvailable)
                        {
                            while (curByte != 2) curByte = nStream.ReadByte(); //дождемся символа начала (curByte == 2)
                            //далее будеи читать пока не будет символа конца сообщения (curByte == 3) или всего буфера (curByte == -1). -1 - это нештатка без символа канца строки
                            curByte = 0;
                            while (curByte != -1 && curByte != 2 && curByte != 3)
                            {
                                curByte = nStream.ReadByte();
                                dataBarcodeCustom[countBytes++] = (byte)curByte;
                            }
                            countBytes--; // - сотрем последний символ (окончания сообщения)
                            string response = Encoding.UTF8.GetString(dataBarcodeCustom, 0, countBytes);
                            OnLogEvent?.Invoke("Read: " + response);
                            OnReadBarcode?.Invoke(response);
                        }

                    }
                }
                catch (Exception ex)
                {
                    OnLogEvent?.Invoke("Ошибка при чтении " + ex.Message);
                }
            }
            nowReading = false;
        }

        private void OnStatusChanged()
        {
            //сюда попадаем при изменении статуса
            OnConnectionChange?.Invoke(IsConnected);
            if (IsConnected)
            {
                OnLogEvent?.Invoke("Соединение со сканером " + remoteIp + ":" + remotePort + " установлено");
            }
            else
            {
                OnLogEvent?.Invoke("Соединение со сканером " + remoteIp + ":" + remotePort + " ПОТЕРЯНО");
            }            
        }
    }
}

//v 1.1 Operator Login
//  - убрал события OnConnectionRestore и OnConnectionLost, оставил только OnConnectionChange
//  - переименовал ReadBarcode -> OnReadBarcode
//  - переименовал BarCode -> Barcode