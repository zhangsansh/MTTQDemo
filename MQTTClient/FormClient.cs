using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Server;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MQTTClient
{
    public partial class FormClient : Form
    {

        IMqttClient mqttClient = null;

        public FormClient()
        {
            InitializeComponent();

            txtIP.Text = "127.0.0.1";
            txtPort.Text = "12345";
            txtUserName.Text = "张三石";
            txtUpwd.Text = "1";
            txtClientId.Text = "CID0001";

            txtTopic.Text = "sub_topic";

        }

        private void FormClient_Load(object sender, EventArgs e)
        {
            mqttClient = new MqttFactory().CreateMqttClient();

            mqttClient.ConnectedAsync += MqttClient_ConnectedAsync;  // 
            mqttClient.DisconnectedAsync += MqttClient_DisconnectedAsync;
            mqttClient.ApplicationMessageReceivedAsync += MqttClient_ApplicationMessageReceivedAsync;
        }

        private Task MqttClient_ConnectedAsync(MqttClientConnectedEventArgs e)
        {
            return Task.Run(new Action(() =>
            {
                DisplayMessage($"连接到MQTT服务端成功.{e.ConnectResult.AssignedClientIdentifier}");
            }));
        }

        private Task MqttClient_DisconnectedAsync(MqttClientDisconnectedEventArgs e)
        {
            return Task.Run(new Action(async () =>
            {
                DisplayMessage($"已断开到MQTT服务端的连接.尝试重新连接");
                try
                {
                    await mqttClient.ReconnectAsync();
                }
                catch (Exception ex)
                {
                    DisplayMessage($"重新连接服务器失败:{ex.Message}");
                }
            }));
        }

        private Task MqttClient_ApplicationMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
        {
            return Task.Run(new Action(() =>
            {
                //e.ApplicationMessage.Payload;
                string msg = e.ApplicationMessage.ConvertPayloadToString();
                DisplayMessage($"接收消息：{msg}\nQoS={e.ApplicationMessage.QualityOfServiceLevel}\n客户端={e.ClientId}\n主题：{e.ApplicationMessage.Topic}");
            }));
        }

        private void DisplayMessage(string contents)
        {
            if (!this.IsHandleCreated)
            {
                return;
            }
            this.BeginInvoke(new Action(() =>
            {
                if (rtbMessage.TextLength >= 40960)
                {
                    rtbMessage.Clear();
                }
                rtbMessage.AppendText($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")}->{contents}\n");
                rtbMessage.ScrollToCaret();
            }));
        }

        private async void btnConn_Click(object sender, EventArgs e)
        {
            try
            {
                MqttClientOptions options = new MqttClientOptionsBuilder()
                 .WithClientId(this.txtClientId.Text)
                 .WithTcpServer(this.txtIP.Text, int.Parse(this.txtPort.Text))
                 .WithCredentials(this.txtUserName.Text, this.txtUpwd.Text).Build();

                //开启
                await mqttClient.ConnectAsync(options);
            }
            catch (Exception ex)
            {
                DisplayMessage($"连接服务端时出现异常：{ex.Message}");
            }
        }

        private async void btnDisconn_Click(object sender, EventArgs e)
        {
            if (mqttClient != null)
            {
                if (mqttClient.IsConnected)
                {
                    await mqttClient.DisconnectAsync();
                }
                mqttClient.Dispose();
            }

        }

        private async void btnSubscribe_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(this.txtTopic.Text))
            {
                DisplayMessage(">>> 请输入主题");
                return;
            }
            //在 MQTT 中有三种 QoS 级别： QuanlityOfService
            //At most once(0) 最多一次
            //At least once(1) 至少一次
            //Exactly once(2) 恰好一次
            MqttClientSubscribeOptions subscribeOption = new MqttClientSubscribeOptionsBuilder().WithTopicFilter(this.txtTopic.Text).Build();
            await mqttClient.SubscribeAsync(subscribeOption);  // 订阅的核心方法SubscribeAsync
            DisplayMessage($">>> 成功订阅主题【{txtTopic.Text}】");
        }

        private async void button4_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(this.txtTopic.Text))
            {
                DisplayMessage(">>> 请输入主题");
                return;
            }
            //在 MQTT 中有三种 QoS 级别： QuanlityOfService
            //At most once(0) 最多一次
            //At least once(1) 至少一次
            //Exactly once(2) 恰好一次
            /*MqttClientSubscribeOptionsBuilder subscribeOptionsBuilder = new MqttClientSubscribeOptionsBuilder();
            MqttClientSubscribeOptions subscribeOption1 = subscribeOptionsBuilder.WithTopicFilter(this.txtTopic.Text).Build();*/

            MqttClientUnsubscribeOptions subscribeOption2 = new MqttClientUnsubscribeOptionsBuilder().WithTopicFilter(this.txtTopic.Text).Build();

            await mqttClient.UnsubscribeAsync(subscribeOption2);
            DisplayMessage($">>> 成功取消订阅主题【{txtTopic.Text}】");
        }

        private async void btnPublish_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(this.txtTopicPublish.Text))
            {
                DisplayMessage(">>> 请输入主题");
                return;
            }

            MqttClientPublishResult result = await mqttClient.PublishStringAsync(
                this.txtTopicPublish.Text,
                this.txtContent.Text,
                MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce);//恰好一次， QoS 级别1   
            DisplayMessage($"发布消息--主题：{this.txtTopicPublish.Text}，消息：{this.txtContent.Text}，结果： {result.ReasonCode}");
        }

        private async void button6_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(this.txtTopic.Text))
            {
                DisplayMessage(">>> 请输入主题");
                return;
            }

            byte[] k = new byte[6] { 0X01, 0X03, 0X00, 0X00, 0X00, 0X01 };
            byte[] r = crc16(k);
            byte[] data = new byte[8];
            Array.Copy(k, 0, data, 0, 6);
            Array.Copy(r, 0, data, 6, 2);

            MqttClientPublishResult result = await mqttClient.PublishBinaryAsync(
                this.txtTopicPublish.Text,
                data.ToList(),
                MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce);//恰好一次， QoS 级别1   
            DisplayMessage($"发布字节消息--主题：{this.txtTopicPublish.Text}，消息：{string.Join(" ", data)}，结果： {result.ReasonCode}");
        }

        public static byte[] CRC16(byte[] data)
        {
            //1 初始化一个16位的寄存器地址 用作初始值
            int crc = 0xffff;
            //2 遍历数据字节
            for (int i = 0; i < data.Length; i++)
            {
                //3将数据字节与寄存器异或
                crc = crc ^ data[i];
                //4对寄存器进行8次迭代，每一次迭代将寄存器右移一位
                for (int j = 0; j < 8; j++)
                {
                    int temp;
                    temp = crc & 1;
                    crc = crc >> 1;//每一次迭代将寄存器右移一位
                    crc = crc & 0x7fff;
                    //5 如果最低位位1，将寄存器与生成多项式0x8005异或，否则只进行右移操作
                    if (temp == 1) crc = crc ^ 0xa001;
                    crc = crc & 0xffff;

                }
            }
            byte[] crc16 = new byte[2];// crc寄存器的高低为进行互换
            crc16[1] = (byte)((crc >> 8) & 0xff); //crc寄存器高八位变成了八低位
            crc16[0] = (byte)(crc & 0xff);// crc寄存器低八位变成了高低位
            return crc16;
        }

        private static byte[] crc16(byte[] data)
        {
            int len = data.Length;
            if (len > 0)
            {
                ushort crc = 0xFFFF;

                for (int i = 0; i < len; i++)
                {
                    crc = (ushort)(crc ^ (data[i]));
                    for (int j = 0; j < 8; j++)
                    {
                        crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
                    }
                }
                byte hi = (byte)((crc & 0xFF00) >> 8);  //高位置
                byte lo = (byte)(crc & 0x00FF);         //低位置

                return new byte[] { lo, hi };
            }
            return new byte[] { 0, 0 };
        }
    }
}
