using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DugaSetup {
 static class Setup {
  static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
  static string InstallDirectory { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","DUGA"); } }
  static string InstalledApp { get { return Path.Combine(InstallDirectory,"DUGA.exe"); } }
  static string Digest(Stream stream) { using(var hash=SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant(); }
  static void VerifyPayload() {
   using(var stream=Assembly.GetManifestResourceStream("DUGA.Core.exe")) {
    if(stream==null || Digest(stream)!=SetupBuild.CoreHash) throw new InvalidDataException("Installer payload verification failed.");
   }
  }
  static bool DugaRunning() {
   try { using(var m=Mutex.OpenExisting(@"Local\FrostLine-Lens-Desktop-Widget")) return true; }
   catch(WaitHandleCannotBeOpenedException){ return false; }
  }
  static int Install(bool desktop) {
   if(DugaRunning()) return 2;
   string root=Path.Combine(Path.GetTempPath(),"DUGA-Setup-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(root);
   string payload=Path.Combine(root,"DUGA-Core.exe");
   try {
    using(var source=Assembly.GetManifestResourceStream("DUGA.Core.exe"))
    using(var output=File.Create(payload)) source.CopyTo(output);
    using(var stream=File.OpenRead(payload)) if(Digest(stream)!=SetupBuild.CoreHash) throw new InvalidDataException("Installer payload hash mismatch.");
    var info=new ProcessStartInfo(payload,desktop?"/S /DESKTOP":"/S"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
    using(var process=Process.Start(info)) { process.WaitForExit(); if(process.ExitCode!=0)return DugaRunning()?2:1; }
    if(!File.Exists(InstalledApp))return 1;
    using(var stream=File.OpenRead(InstalledApp))return Digest(stream)==SetupBuild.AppHash?0:1;
   } finally {
    try{if(File.Exists(payload))File.Delete(payload);Directory.Delete(root,false);}catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }
  static Window LoadWindow() {using(var stream=Assembly.GetManifestResourceStream("DUGA.SetupWindow.xaml"))return (Window)XamlReader.Load(stream);}
  static T Find<T>(Window w,string name) where T:class {var control=w.FindName(name) as T;if(control==null)throw new InvalidOperationException(name);return control;}
  static Brush Color(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
  static void SavePreview(Window w,string file,double dpi) {
   var shell=(FrameworkElement)w.Content;
   shell.Measure(new Size(w.Width,w.Height)); shell.Arrange(new Rect(0,0,w.Width,w.Height)); shell.UpdateLayout();
   var bmp=new RenderTargetBitmap((int)Math.Round(w.Width*dpi/96),(int)Math.Round(w.Height*dpi/96),dpi,dpi,PixelFormats.Pbgra32);
   bmp.Render(shell);
   var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); using(var f=File.Create(file))png.Save(f);
  }
  [STAThread] static int Main(string[] args) {
   try {
    AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges",false);
    if(args.Contains("/S")||args.Contains("--silent")){VerifyPayload();return Install(args.Contains("/DESKTOP"));}
    var app=new Application();
    var w=LoadWindow();w.Title="DUGA "+SetupBuild.Version+" Setup";
    w.Icon=FrostLineLens.DugaBrand.AtSize(32);
    Find<Image>(w,"BrandHeader").Source=FrostLineLens.DugaBrand.AtSize(32);
    Find<Image>(w,"BrandHero").Source=FrostLineLens.DugaBrand.AtSize(256);
    var primary=Find<Button>(w,"Primary");var cancel=Find<Button>(w,"Cancel");var close=Find<Button>(w,"CloseButton");
    var en=Find<Button>(w,"English");var ru=Find<Button>(w,"Russian");var desktop=Find<CheckBox>(w,"Desktop");
    var status=Find<TextBlock>(w,"Status");var progress=Find<ProgressBar>(w,"Progress");
    var location=Find<TextBlock>(w,"Location");var head=Find<TextBlock>(w,"Headline");var description=Find<TextBlock>(w,"Description");
    var footer=Find<TextBlock>(w,"FooterText");var label=Find<TextBlock>(w,"LocationLabel");
    Find<TextBlock>(w,"VersionTag").Text=SetupBuild.Version;
    bool russian=false,busy=false,done=false;int result=0;
    Func<string,string,string> L=(english,russianText)=>russian?russianText:english;
    Action refresh=()=>{
     head.Text=done?L("DUGA is ready","DUGA готова"):L("Install DUGA","Установка DUGA");
     description.Text=done?L("Your new radial launcher is installed.","Новая версия виджета установлена."):L("Your shortcuts, organized around a single orb.","Все ярлыки вокруг одного шара.");
     label.Text=L("Installation location","Папка установки");
     location.Text=InstallDirectory;
     desktop.Content=L("Create a desktop shortcut","Создать ярлык на рабочем столе");
     footer.Text=L("LOCAL INSTALLATION","ЛОКАЛЬНАЯ УСТАНОВКА");
     cancel.Content=done?L("Close","Закрыть"):L("Cancel","Отмена");
     primary.Content=done?L("Launch DUGA","Запустить"):busy?L("Installing…","Установка…"):L("Install","Установить");
     en.Background=Color(russian?"#20262F":"#334657");ru.Background=Color(russian?"#334657":"#20262F");
     en.Foreground=Color(russian?"#9CABBC":"#E3EFF9");ru.Foreground=Color(russian?"#E3EFF9":"#9CABBC");
     if(busy)status.Text=L("Installing DUGA. Please wait…","Устанавливаем DUGA. Подождите…");
     else if(done)status.Text=L("Your settings and shortcuts have been kept.","Ваши настройки и ярлыки сохранены.");
     else if(result==2)status.Text=L("Exit DUGA from its system tray, then try again.","Выйдите из DUGA через трей и повторите попытку.");
     else if(result!=0)status.Text=L("Installation did not complete. Check the folder and try again.","Установка не завершена. Проверьте папку и повторите.");
     else status.Text=L("No administrator rights required. Settings are kept.","Права администратора не нужны. Настройки сохраняются.");
     status.Foreground=Color(result!=0&&!busy?"#F2C2B2":"#9CABBC");
    };
    en.Click+=(s,e)=>{russian=false;refresh();};ru.Click+=(s,e)=>{russian=true;refresh();};
    var title=Find<Border>(w,"TitleBar");
    title.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed&&!busy)try{w.DragMove();}catch(InvalidOperationException){}};
    close.Click+=(s,e)=>{if(!busy)w.Close();};cancel.Click+=(s,e)=>{if(!busy)w.Close();};
    w.Closing+=(s,e)=>{if(busy)e.Cancel=true;};
    primary.Click+=async(s,e)=>{
     if(busy)return;
     if(done){try{Process.Start(new ProcessStartInfo(InstalledApp){UseShellExecute=true});w.Close();}catch{result=1;done=false;refresh();}return;}
     if(DugaRunning()){result=2;refresh();return;}
     busy=true;result=0;primary.IsEnabled=cancel.IsEnabled=close.IsEnabled=desktop.IsEnabled=false;
     progress.Visibility=Visibility.Visible;progress.IsIndeterminate=true;refresh();
     bool shortcut=desktop.IsChecked==true;
     try {result=await Task.Run(()=>Install(shortcut));}catch{result=1;}
     busy=false;done=result==0;progress.IsIndeterminate=false;progress.Visibility=Visibility.Collapsed;
     primary.IsEnabled=cancel.IsEnabled=close.IsEnabled=true;desktop.IsEnabled=!done;refresh();
    };
    w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&!busy){w.Close();e.Handled=true;}};
    refresh();
    VerifyPayload();
    if(args.Length==2&&args[0]=="--preview") {
     location.Text=@"%LOCALAPPDATA%\Programs\DUGA";
     SavePreview(w,args[1]+"-en.png",96);
     russian=true;refresh();location.Text=@"%LOCALAPPDATA%\Programs\DUGA";
     SavePreview(w,args[1]+"-ru.png",144);
     File.WriteAllText(args[1]+".txt","PASS: embedded payload SHA-256 verified; native WPF dark setup rendered at 96 and 144 DPI; installation not executed.");
     return 0;
    }
    bool created;
    using(var gate=new Mutex(false,@"Local\DUGA-Setup-UI",out created)){
     if(!created)return 1;
     app.Run(w);
    }
    return 0;
   } catch(Exception ex) {
    if(args.Length==2&&args[0]=="--preview"){File.WriteAllText(args[1]+".error.txt",ex.ToString());return 1;}
    if(args.Contains("/S")||args.Contains("--silent"))return 1;
    MessageBox.Show(ex.Message,"DUGA Setup",MessageBoxButton.OK,MessageBoxImage.Error);return 1;
   }
  }
 }
}
