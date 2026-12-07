using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FolderLink {
 sealed class MainForm : Form {
  readonly TextBox folder=new TextBox(), link=new TextBox();
  readonly ComboBox networks=new ComboBox();
  readonly NumericUpDown port=new NumericUpDown();
  readonly Button choose=new Button(),start=new Button(),stop=new Button(),copy=new Button(),open=new Button(),online=new Button(),offline=new Button();
  readonly RadioButton localLink=new RadioButton(),publicLink=new RadioButton();
  readonly PictureBox qr=new PictureBox();
  readonly Label status=new Label();
  readonly Timer monitor=new Timer { Interval=1000 };
  readonly Color ink=Color.FromArgb(20,43,56),accent=Color.FromArgb(0,107,90);
  ShareServer server;
  OnlineTunnel tunnel;
  string publicAddress;
  bool connecting;

  public MainForm() {
   Text="FolderLink — Local & online sharing";Size=new Size(840,850);MinimumSize=new Size(760,800);
   StartPosition=FormStartPosition.CenterScreen;Font=new Font("Segoe UI",10);
   BackColor=Color.FromArgb(244,247,248);ForeColor=ink;AutoScaleMode=AutoScaleMode.Dpi;
   var root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(28),ColumnCount=1,RowCount=10 };
   Controls.Add(root);
   foreach(int h in new[]{55,42,75,72,54,64,38}) root.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
   root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   root.RowStyles.Add(new RowStyle(SizeType.Absolute,54));root.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
   root.Controls.Add(new Label { Text="FolderLink",Font=new Font("Segoe UI",26,FontStyle.Bold),AutoSize=true },0,0);
   root.Controls.Add(new Label { Text="Your folder. Every device. Any network.",AutoSize=true,ForeColor=Color.FromArgb(82,102,114) },0,1);

   var fp=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=2 };
   fp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));fp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));
   fp.Controls.Add(new Label { Text="1. Choose the folder to share",AutoSize=true },0,0);
   folder.Dock=DockStyle.Fill;folder.AccessibleName="Folder path";fp.Controls.Add(folder,0,1);
   Setup(choose,"Choose folder",false);fp.Controls.Add(choose,1,1);root.Controls.Add(fp,0,2);

   var np=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=2 };
   np.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));np.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));
   np.Controls.Add(new Label { Text="2. Local network address",AutoSize=true },0,0);
   np.Controls.Add(new Label { Text="Port",AutoSize=true },1,0);
   networks.DropDownStyle=ComboBoxStyle.DropDownList;networks.Dock=DockStyle.Fill;networks.AccessibleName="Network address";np.Controls.Add(networks,0,1);
   port.Minimum=1024;port.Maximum=65535;port.Value=8080;port.Dock=DockStyle.Fill;port.AccessibleName="Server port";np.Controls.Add(port,1,1);root.Controls.Add(np,0,3);

   var buttons=new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false };
   Setup(start,"Start sharing",true);Setup(stop,"Stop sharing",false);Setup(online,"Go online",true);Setup(offline,"Go offline",false);
   foreach(var b in new[]{start,stop,online,offline}) { b.Dock=DockStyle.None;b.Size=new Size(145,38);buttons.Controls.Add(b); }
   root.Controls.Add(buttons,0,4);
   status.Text="Choose a folder. Go online to allow access from any network.";
   status.Dock=DockStyle.Fill;status.Padding=new Padding(0,8,0,0);root.Controls.Add(status,0,5);
   var modes=new FlowLayoutPanel { Dock=DockStyle.Fill };
   localLink.Text="Local link / QR";localLink.AutoSize=true;localLink.Checked=true;
   publicLink.Text="Online link / QR";publicLink.AutoSize=true;
   modes.Controls.Add(localLink);modes.Controls.Add(publicLink);root.Controls.Add(modes,0,6);
   qr.Dock=DockStyle.Fill;qr.SizeMode=PictureBoxSizeMode.Zoom;qr.BackColor=Color.White;qr.AccessibleName="QR code for the selected share link";root.Controls.Add(qr,0,7);
   var lp=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=3,Padding=new Padding(0,10,0,0) };
   lp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));lp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));lp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
   link.ReadOnly=true;link.Dock=DockStyle.Fill;link.AccessibleName="Share link";lp.Controls.Add(link,0,0);
   Setup(copy,"Copy link",false);Setup(open,"Open link",false);lp.Controls.Add(copy,1,0);lp.Controls.Add(open,2,0);root.Controls.Add(lp,0,8);
   root.Controls.Add(new Label { Text="Online: anyone with the full link can read and download via Cloudflare.\nKeep this app open and the PC awake. Stop sharing disconnects everyone.",Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),ForeColor=Color.FromArgb(82,102,114) },0,9);

   choose.Click+=delegate {
    using(var d=new FolderBrowserDialog { Description="Choose the folder to share",ShowNewFolderButton=false }) {
     if(Directory.Exists(folder.Text)) d.SelectedPath=folder.Text;
     if(d.ShowDialog(this)==DialogResult.OK) { folder.Text=d.SelectedPath;BeginShare(); }
    }
   };
   start.Click+=delegate { if(folder.Text.Length==0)choose.PerformClick();else BeginShare(); };
   stop.Click+=delegate { StopShare(); };
   online.Click+=async delegate { await GoOnline(); };
   offline.Click+=delegate { GoOffline();status.Text="Online sharing is OFF. Local sharing is still available."; };
   networks.SelectedIndexChanged+=delegate { UpdateLink(); };
   localLink.CheckedChanged+=delegate { UpdateLink(); };publicLink.CheckedChanged+=delegate { UpdateLink(); };
   copy.Click+=delegate { try { Clipboard.SetText(link.Text);status.Text=publicLink.Checked?"Online link copied — send it to a device on any network.":"Local link copied — send it to a device on the same Wi-Fi / LAN."; } catch(Exception ex) { MessageBox.Show(this,ex.Message,"Cannot copy link"); } };
   open.Click+=delegate { try { System.Diagnostics.Process.Start(link.Text); } catch(Exception ex) { MessageBox.Show(this,ex.Message,"Cannot open browser"); } };
   monitor.Tick+=delegate {
    if(tunnel!=null && !connecting && !tunnel.IsRunning) {
     GoOffline();status.Text="Online connection ended. Local sharing is still on. Click Go online to reconnect.";
    }
   };
   FormClosing+=delegate { monitor.Stop();StopShare(); };
   FormClosed+=delegate { monitor.Dispose(); };
   LoadNetworks();SyncButtons();monitor.Start();
   Shown+=delegate { BeginInvoke(new Action(delegate { choose.PerformClick(); })); };
  }
  void Setup(Button b,string text,bool primary) {
   b.Text=text;b.Size=new Size(140,38);b.Dock=DockStyle.Fill;b.FlatStyle=FlatStyle.Flat;
   b.FlatAppearance.BorderColor=Color.FromArgb(183,201,206);b.BackColor=primary?accent:Color.White;
   b.ForeColor=primary?Color.White:ink;b.Cursor=Cursors.Hand;b.Margin=new Padding(3);
  }
  void LoadNetworks() {
   networks.Items.Clear();
   foreach(var ni in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).OrderBy(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?0:1))
    foreach(var a in ni.GetIPProperties().UnicastAddresses.Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork))
     networks.Items.Add(new AddressItem { Ip=a.Address.ToString(),Name=ni.Name });
   if(networks.Items.Count==0)networks.Items.Add(new AddressItem { Ip="127.0.0.1",Name="This PC only" });
   networks.SelectedIndex=0;
  }
  void SyncButtons() {
   bool sharing=server!=null;
   choose.Enabled=start.Enabled=port.Enabled=folder.Enabled=!sharing;
   stop.Enabled=copy.Enabled=open.Enabled=localLink.Enabled=sharing;
   online.Enabled=sharing && tunnel==null;
   offline.Enabled=tunnel!=null;
   online.Text=connecting?"Connecting…":"Go online";
   publicLink.Enabled=sharing && publicAddress!=null;
  }
  void BeginShare() {
   StopShare();
   try { server=new ShareServer(folder.Text,(int)port.Value,null);server.Start();status.Text="Local sharing is ON. Click Go online for access from any network.";SyncButtons();UpdateLink(); }
   catch(Exception ex) { StopShare();MessageBox.Show(this,ex.Message+"\n\nIf the port is busy, choose another port.","Could not start sharing",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
  }
  async Task GoOnline() {
   if(server==null || tunnel!=null)return;
   var attempt=new OnlineTunnel();tunnel=attempt;connecting=true;
   status.Text="Connecting online… You can cancel with Go offline. Anyone with the full online link will have access.";SyncButtons();
   int sharePort=server.Port;
   try {
    string address=await Task.Run(()=>attempt.StartAsync(sharePort));
    if(IsDisposed || tunnel!=attempt)return;
    publicAddress=address;connecting=false;publicLink.Checked=true;SyncButtons();UpdateLink();
    status.Text="Online sharing is ON — use the HTTPS link from any network. A new link may take a minute to become reachable.";
   } catch(Exception ex) {
    if(IsDisposed || tunnel!=attempt)return;
    GoOffline();status.Text="Could not go online. Local sharing is still on.";
    MessageBox.Show(this,ex.Message,"Online sharing unavailable",MessageBoxButtons.OK,MessageBoxIcon.Warning);
   } finally { if(tunnel!=attempt)attempt.Dispose(); }
  }
  void GoOffline() {
   var previous=tunnel;tunnel=null;publicAddress=null;connecting=false;
   if(previous!=null)previous.Dispose();localLink.Checked=true;SyncButtons();UpdateLink();
  }
  void UpdateLink() {
   if(server==null || networks.SelectedItem==null)return;
   link.Text=(publicLink.Checked && publicAddress!=null?publicAddress:"http://"+((AddressItem)networks.SelectedItem).Ip+":"+server.Port)+server.Prefix;
   var old=qr.Image;qr.Image=Program.MakeQr(link.Text);if(old!=null)old.Dispose();
  }
  void StopShare() {
   GoOffline();if(server!=null) { server.Dispose();server=null; }
   SyncButtons();link.Clear();var old=qr.Image;qr.Image=null;if(old!=null)old.Dispose();
   status.Text="Sharing is OFF — no files are being served.";
  }
  sealed class AddressItem { public string Ip,Name;public override string ToString() { return Ip+" — "+Name; } }
 }
}
