using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FrostLineLens {
sealed partial class LensWindow {
 static string MainCategory {get{return L10n.T("На главную дугу","Main arc");}}
 static string[] ImportCategories {get{return new[]{ L10n.T("Работа","Work"),L10n.T("Фото и видео","Photo & Video"),L10n.T("Звук","Audio"),"3D",L10n.T("Инструменты","Tools"),L10n.T("Игры","Games"),L10n.T("Другое","Other") };}}
 static readonly int[] ImportIcons={2,5,3,0,6,4,0};
 bool shortcutOrganizerOpen;
 sealed class ImportRow {
  public string Name{get;set;}
  public string Category{get;set;}
  public string Status{get;set;}
  public bool Include{get;set;}
  public bool CanImport{get;set;}
  public string Source,Copy;
 }
 sealed class ManageRow {
  public string Name{get;set;}
  public string Place{get;set;}
  public int Root,Child,Grandchild=-1;
  public bool Movable;
 }
 sealed class OrganizerCategory {
  public int Root;
  public string Display{get;set;}
 }
 sealed class ImportResult { public int Added,Duplicates,Rejected,Overflow; }
 static string GuessImportCategory(string name){
  var n=name.ToLowerInvariant();
  string[][] tokens={
   new[]{"excel","word","powerpoint","outlook","empower","openlab","chems","veeam","реестр","notion","office","obsidian"},
   new[]{"photoshop","resolve","lightroom","premiere","after effects","photo","scan tailor","scantailor","hdr","gyrof","ffmpeg","handbrake","obs studio","chainner","raw"},
   new[]{"aura","laura","foobar","audacity","sound","audio","voice","music","projectm","reaper","equalizer","foobar","aimp"},
   new[]{"blender","3d","mesh","freecad","cura","slicer","freemocap","fspy","fusion","autocad"},
   new[]{"codex","powershell","visual studio","paint","terminal","github","nana","7-zip","windhawk","powertoys","browser","firefox","chrome","windows","localsend","duga","telegram","explorer","проводник"},
   new[]{"steam","alan wake","epic games","gog galaxy","xbox","ubisoft","battle.net","minecraft"}};
  for(int i=0;i<tokens.Length;i++)if(tokens[i].Any(n.Contains))return ImportCategories[i];
  return ImportCategories.Last();
 }
 HashSet<string> ExistingShortcutKeys(){
  var all=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var target in targets.Concat(branches.SelectMany(g=>g.SelectMany(b=>new[]{b.Target}.Concat(b.Children.Select(c=>c.Target)))))){
   if(IsVirtualTarget(target))continue;
   all.Add(target);
   string archive;byte[] content;if(ArchivedShortcutType(target)&&TryShortcutCopyInfo(target,out archive,out content))all.Add(archive);
  }
  return all;
 }
 List<ImportRow> PreviewDesktopLinks(IEnumerable<string> folders){
  var existing=ExistingShortcutKeys();
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var rows=new List<ImportRow>();
  foreach(var folder in folders.Where(p=>!String.IsNullOrEmpty(p)).Distinct(StringComparer.OrdinalIgnoreCase)){
   string[] files;
   try{files=Directory.GetFiles(folder,"*",SearchOption.TopDirectoryOnly);}
   catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}catch(System.Security.SecurityException){continue;}
   foreach(var source in files.Where(ArchivedShortcutType).OrderBy(p=>Path.GetFileName(p),StringComparer.CurrentCultureIgnoreCase)){
    string name=Path.GetFileNameWithoutExtension(source);
    if(String.IsNullOrWhiteSpace(name))name=Path.GetFileName(source);
    string copy;byte[] content;bool readable=TryShortcutCopyInfo(source,out copy,out content);
    bool duplicate=readable&&(existing.Contains(source)||existing.Contains(copy)||!seen.Add(copy));
    bool can=readable&&!duplicate;
    rows.Add(new ImportRow{Source=source,Copy=copy,Name=name,Category=GuessImportCategory(name),CanImport=can,Include=can,Status=duplicate?L10n.T("Уже есть / повтор","Already added / duplicate"):readable?L10n.T("Готов к импорту","Ready to import"):L10n.T("Не удалось прочитать","Could not read")});
   }
  }
  return rows.OrderBy(x=>x.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
 }
 int ExactCategory(string name){
  for(int i=0;i<labels.Count;i++)if(IsVirtualTarget(targets[i])&&String.Equals(RootDisplayName(i),name,StringComparison.CurrentCultureIgnoreCase))return i;
  return -1;
 }
 int AddOrganizerCategory(string name,int icon){
  int i=labels.Count;Links(i);labels.Add(name);targets.Add(VirtualTarget(icon));return i;
 }
 ImportResult ApplyDesktopImport(IEnumerable<ImportRow> selection){
  var result=new ImportResult();var existing=ExistingShortcutKeys();
  foreach(var row in selection.Where(x=>x.Include&&x.CanImport)){
   string copy;byte[] bytes;
   if(!TryShortcutCopyInfo(row.Source,out copy,out bytes)||!String.Equals(copy,row.Copy,StringComparison.OrdinalIgnoreCase)){result.Rejected++;continue;}
   if(existing.Contains(row.Source)||existing.Contains(copy)){result.Duplicates++;continue;}
   string name=(row.Category??ImportCategories.Last()).Trim();
   bool root=String.Equals(name,MainCategory,StringComparison.Ordinal);
   int index=-1;string groupName=name;
   if(!root){
    if(!ValidVirtualName(name)||name.Length==0){result.Rejected++;continue;}
    for(int part=1;;part++){
     string suffix=part==1?"":" "+part;
     groupName=name.Substring(0,Math.Min(name.Length,64-suffix.Length))+suffix;
     index=ExactCategory(groupName);
     if(index<0||Links(index).Count<WingLimit)break;
    }
   }
   if(index<0&&labels.Count>=64){result.Overflow++;continue;}
   string saved;
   if(!TryKeepShortcutTarget(row.Source,out saved)||!String.Equals(saved,row.Copy,StringComparison.OrdinalIgnoreCase)){result.Rejected++;continue;}
   if(result.Added==0)RememberShortcutEdit();
   if(root){Links(labels.Count);labels.Add(row.Name);targets.Add(saved);}
   else{
    if(index<0){int icon=Array.IndexOf(ImportCategories,name);index=AddOrganizerCategory(groupName,icon<0?0:ImportIcons[icon]);}
    Links(index).Add(new Branch(row.Name,saved));
   }
   existing.Add(saved);result.Added++;
  }
  if(result.Added>0)FinishOrganizerEdit();
  return result;
 }
 List<ManageRow> OrganizerRows(){
  var rows=new List<ManageRow>();
  for(int i=0;i<labels.Count;i++){
   var group=Links(i);bool virtualGroup=IsVirtualTarget(targets[i]);
   rows.Add(new ManageRow{Name=RootDisplayName(i),Place=virtualGroup?L10n.T("Категория · ","Category · ")+group.Count:MainCategory,Root=i,Child=-1,Movable=!virtualGroup&&group.Count==0});
   for(int j=0;j<group.Count;j++){
    var branch=group[j];var root=RootDisplayName(i);
    rows.Add(new ManageRow{Name=branch.Name,Place=root,Root=i,Child=j,Movable=true});
    for(int k=0;k<branch.Children.Count;k++)rows.Add(new ManageRow{Name=branch.Children[k].Name,Place=root+" › "+branch.Name,Root=i,Child=j,Grandchild=k,Movable=true});
   }
  }
  return rows;
 }
 string BatchMoveOrganizer(IEnumerable<ManageRow> selected,int destination){
  var rows=selected.ToArray();
  if(rows.Length==0)return L10n.T("Выбери один или несколько ярлыков.","Select one or more shortcuts.");
  if(rows.Any(x=>!x.Movable))return L10n.T("Категории и ярлыки с вложениями нельзя переносить этим способом.","Categories and shortcuts with children cannot be moved this way.");
  if(destination>=0&&(destination>=labels.Count||!IsVirtualTarget(targets[destination])))return L10n.T("Выбери категорию назначения.","Select a destination category.");
  var moves=rows.Where(x=>x.Child<0?destination>=0:x.Grandchild>=0||x.Root!=destination).ToArray();
  if(moves.Any(x=>x.Grandchild>=0&&moves.Any(parent=>parent.Grandchild<0&&parent.Child==x.Child&&parent.Root==x.Root)))
   return L10n.T("Выбери либо ярлык с вложениями, либо его вложения.","Select the parent shortcut or its children, not both.") ;
  if(moves.Length==0)return L10n.T("Эти ярлыки уже на выбранном месте.","These shortcuts are already in the selected location.");
  if(destination<0&&labels.Count+moves.Length>64)return L10n.T("На главной дуге не хватает мест (предел 64). Ничего не перенесено.","The main arc has a limit of 64 shortcuts. Nothing was moved.");
  if(destination>=0&&Links(destination).Count+moves.Length>WingLimit)return L10n.T("В категории не хватает мест (предел ","The category is full (limit: ")+WingLimit+L10n.T("). Ничего не перенесено.","). Nothing was moved.");
  var payload=moves.Select(x=>x.Child<0?new Branch(labels[x.Root],targets[x.Root]){Icon=RootIcon(x.Root)}:BranchAt(new MoveRef(x.Root,x.Child,x.Grandchild))).ToArray();
  var dest=destination<0?null:Links(destination);
  RememberShortcutEdit();
  foreach(var x in moves.Where(x=>x.Grandchild>=0).OrderByDescending(x=>x.Grandchild))Links(x.Root)[x.Child].Children.RemoveAt(x.Grandchild);
  foreach(var x in moves.Where(x=>x.Child>=0&&x.Grandchild<0).OrderByDescending(x=>x.Child))Links(x.Root).RemoveAt(x.Child);
  foreach(var x in moves.Where(x=>x.Child<0).OrderByDescending(x=>x.Root)){labels.RemoveAt(x.Root);targets.RemoveAt(x.Root);branches.RemoveAt(x.Root);}
  if(dest!=null)dest.AddRange(payload);else foreach(var item in payload){var list=Links(labels.Count);list.AddRange(item.Children);SetRootIcon(list,item.Icon);labels.Add(item.Name);targets.Add(item.Target);}
  FinishOrganizerEdit();return L10n.T("Перенесено: ","Moved: ")+moves.Length+".";
 }
 string NameOrganizerCategory(string raw,int existing){
  string name=(raw??"").Trim();
  if(name.Length==0||!ValidVirtualName(name)||name==MainCategory)return L10n.T("Введи название категории (до 64 символов).","Enter a category name (up to 64 characters).");
  int duplicate=ExactCategory(name);
  if(duplicate>=0&&duplicate!=existing)return L10n.T("Категория с таким названием уже есть.","A category with this name already exists.");
  if(existing<0&&labels.Count>=64)return L10n.T("На главной дуге нет места для новой категории.","There is no room on the main arc for another category.");
  if(existing>=0&&(existing>=labels.Count||!IsVirtualTarget(targets[existing])))return L10n.T("Выбери категорию в списке назначения.","Select a category from the destination list.");
  if(existing>=0&&name==labels[existing])return L10n.T("Название не изменилось.","The name has not changed.");
  RememberShortcutEdit();
  if(existing<0)AddOrganizerCategory(name,0);else labels[existing]=name;
  FinishOrganizerEdit();
  return existing<0?L10n.T("Категория создана.","Category created."):L10n.T("Категория переименована.","Category renamed.");
 }
 void FinishOrganizerEdit(){page=Math.Max(0,Math.Min(page,Pages-1));RefreshPage();SaveSettings();}
 static DataGrid OrganizerGrid(){
  var g=new DataGrid{AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,CanUserReorderColumns=false,
   SelectionMode=DataGridSelectionMode.Extended,SelectionUnit=DataGridSelectionUnit.FullRow,HeadersVisibility=DataGridHeadersVisibility.Column,
   RowHeight=32,ColumnHeaderHeight=35,GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,BorderThickness=new Thickness(1)};
  if(!SystemParameters.HighContrast){
   g.Background=BrushFrom("#24272F");g.RowBackground=BrushFrom("#24272F");g.AlternatingRowBackground=BrushFrom("#292C34");
   g.Foreground=BrushFrom("#EEF1F7");g.BorderBrush=BrushFrom("#505662");g.HorizontalGridLinesBrush=BrushFrom("#373D48");
   var h=new Style(typeof(DataGridColumnHeader));h.Setters.Add(new Setter(Control.BackgroundProperty,BrushFrom("#343946")));h.Setters.Add(new Setter(Control.ForegroundProperty,BrushFrom("#FFFFFF")));h.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,0,9,0)));g.ColumnHeaderStyle=h;
  }
  return g;
 }
 static DataGridTextColumn OrganizerTextColumn(string header,string key,double width=1){
  return new DataGridTextColumn{Header=header,Binding=new Binding(key),IsReadOnly=true,Width=new DataGridLength(width)};
 }
 static Button OrganizerButton(string title,Action action){
  var b=new Button{Content=title,Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,0,7,5),MinHeight=30};
  if(!SystemParameters.HighContrast){
   b.Background=BrushFrom("#373F50");b.Foreground=BrushFrom("#F1F5FC");b.BorderBrush=BrushFrom("#58647A");
   var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
   border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
   border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
   var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(presenter);
   var template=new ControlTemplate(typeof(Button)){VisualTree=border};
   var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Control.BackgroundProperty,BrushFrom("#49566D")));template.Triggers.Add(hover);
   b.Template=template;
  }
  b.Click+=(s,e)=>action();return b;
 }
 static void DockAt(DockPanel panel,UIElement item,Dock dock){DockPanel.SetDock(item,dock);panel.Children.Add(item);}
 static TextBlock OrganizerNote(string message){return new TextBlock{Text=message,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,9)};}
 Window BuildShortcutOrganizer(bool showImport,Func<List<ImportRow>> loadDesktop){
  bool hc=SystemParameters.HighContrast;
  var w=new Window{Icon=DugaBrand.AtSize(32),Title=L10n.T("DUGA · Управление ярлыками","DUGA · Manage shortcuts"),Width=800,Height=550,MinWidth=630,MinHeight=410,
   Background=hc?SystemColors.WindowBrush:BrushFrom("#1D2027"),Foreground=hc?SystemColors.WindowTextBrush:BrushFrom("#EEF1F7"),
   WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false,FontFamily=new FontFamily("Segoe UI"),FontSize=13};
  OrganizerTheme.Apply(w);
  var shell=new DockPanel{Margin=new Thickness(15)};w.Content=shell;
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,10,0,0)};
  var close=OrganizerButton(L10n.T("Закрыть","Close"),w.Close);close.IsCancel=true;footer.Children.Add(close);DockAt(shell,footer,Dock.Bottom);
  var title=OrganizerNote(L10n.T("Управление ярлыками","Manage shortcuts"));title.FontSize=22;title.FontWeight=FontWeights.SemiBold;DockAt(shell,title,Dock.Top);
  var tabs=new TabControl{Background=w.Background,Foreground=w.Foreground,Padding=new Thickness(9)};shell.Children.Add(tabs);
  var manage=new DockPanel{Margin=new Thickness(9)};var import=new DockPanel{Margin=new Thickness(9)};
  var manageTab=new TabItem{Header=L10n.T("Мои ярлыки","My shortcuts"),Content=manage};var importTab=new TabItem{Header=L10n.T("Импорт с рабочего стола","Import from desktop"),Content=import}; 
  tabs.Items.Add(manageTab);tabs.Items.Add(importTab);
  var g=OrganizerGrid();g.IsReadOnly=true;g.Columns.Add(OrganizerTextColumn(L10n.T("Ярлык","Shortcut"),"Name",295));g.Columns.Add(OrganizerTextColumn(L10n.T("Где находится","Location"),"Place",230));
  var bar=new WrapPanel();var choose=new ComboBox{DisplayMemberPath="Display",SelectedValuePath="Root",Width=215,MinHeight=29,Margin=new Thickness(0,0,8,5)};
  var note=OrganizerNote(L10n.T("Ctrl или Shift: выделить несколько ярлыков. Выбери, куда их перенести.","Use Ctrl or Shift to select multiple shortcuts, then choose where to move them."));
  var mStatus=OrganizerNote("");var name=new TextBox{Width=215,MaxLength=64,MinHeight=29,Margin=new Thickness(0,0,8,5)};
  name.ToolTip=L10n.T("Название категории","Category name");System.Windows.Automation.AutomationProperties.SetName(name,L10n.T("Название категории","Category name"));
  Action refreshManage=()=>{
   int previous=(choose.SelectedItem as OrganizerCategory??new OrganizerCategory{Root=-1}).Root;
   var groups=new List<OrganizerCategory>{new OrganizerCategory{Root=-1,Display=MainCategory}};
   for(int i=0;i<labels.Count;i++)if(IsVirtualTarget(targets[i]))
    groups.Add(new OrganizerCategory{Root=i,Display=RootDisplayName(i)+"  ("+Links(i).Count+"/"+WingLimit+")"});
   choose.ItemsSource=groups;choose.SelectedItem=groups.Find(q=>q.Root==previous)??groups[0];
   g.ItemsSource=OrganizerRows();
  };
  bar.Children.Add(choose);
  bar.Children.Add(OrganizerButton(L10n.T("Перенести выбранное","Move selected"),()=>{
   var result=BatchMoveOrganizer(g.SelectedItems.Cast<ManageRow>(),(choose.SelectedItem as OrganizerCategory??new OrganizerCategory{Root=-1}).Root);mStatus.Text=result;
   if(result.StartsWith(L10n.T("Перенесено:","Moved:"),StringComparison.Ordinal))refreshManage();
  }));
  bar.Children.Add(OrganizerButton(L10n.T("Изменить значок…","Change icon…"),()=>{
   var row=g.SelectedItems.Count==1?g.SelectedItem as ManageRow:null;
   if(row==null){mStatus.Text=L10n.T("Выберите один ярлык.","Select one shortcut.");return;}
   var move=new MoveRef(row.Root,row.Child,row.Grandchild);if(!IsValidMove(move))return;
   EditShortcutIcon(row.Root,row.Child<0?null:BranchAt(move),w);refreshManage();
  }));
  var groupBar=new WrapPanel();groupBar.Children.Add(name);
  groupBar.Children.Add(OrganizerButton(L10n.T("Создать категорию","Create category"),()=>{mStatus.Text=NameOrganizerCategory(name.Text,-1);if(mStatus.Text==L10n.T("Категория создана.","Category created.")){name.Clear();refreshManage();}}));
  groupBar.Children.Add(OrganizerButton(L10n.T("Переименовать выбранную категорию","Rename selected category"),()=>{
   var selected=choose.SelectedItem as OrganizerCategory;if(selected==null||selected.Root<0){mStatus.Text=L10n.T("Выбери категорию в списке назначения.","Select a category from the destination list.");return;}
   mStatus.Text=NameOrganizerCategory(name.Text,selected.Root);
   if(mStatus.Text==L10n.T("Категория переименована.","Category renamed.")){name.Clear();refreshManage();}
  }));
  DockAt(manage,note,Dock.Top);DockAt(manage,bar,Dock.Top);DockAt(manage,groupBar,Dock.Top);DockAt(manage,mStatus,Dock.Bottom);manage.Children.Add(g);

  var ig=OrganizerGrid();ig.SelectionMode=DataGridSelectionMode.Single;
  var tick=new FrameworkElementFactory(typeof(CheckBox));tick.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
  tick.SetBinding(ToggleButton.IsCheckedProperty,new Binding("Include"){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
  tick.SetBinding(UIElement.IsEnabledProperty,new Binding("CanImport"));
  ig.Columns.Add(new DataGridTemplateColumn{Header=L10n.T("Взять","Import"),Width=56,CellTemplate=new DataTemplate{VisualTree=tick}});
  ig.Columns.Add(OrganizerTextColumn(L10n.T("Ярлык","Shortcut"),"Name",195));
  var cats=new DataGridTemplateColumn{Header=L10n.T("Категория","Category"),Width=new DataGridLength(155)};
  ig.Columns.Add(cats);ig.Columns.Add(OrganizerTextColumn(L10n.T("Статус","Status"),"Status",135));
  List<ImportRow> preview=null;
  var iStatus=OrganizerNote("");
  Action<List<ImportRow>> showRows=rows=>{
   preview=rows;
   var options=new List<string>{MainCategory};options.AddRange(ImportCategories);
   for(int i=0;i<labels.Count;i++)if(IsVirtualTarget(targets[i]))options.Add(RootDisplayName(i));
   var factory=new FrameworkElementFactory(typeof(ComboBox));factory.SetValue(ItemsControl.ItemsSourceProperty,options.Distinct(StringComparer.CurrentCultureIgnoreCase).ToArray());
   factory.SetBinding(UIElement.IsEnabledProperty,new Binding("CanImport"));
   factory.SetBinding(Selector.SelectedItemProperty,new Binding("Category"){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
   cats.CellTemplate=new DataTemplate{VisualTree=factory};ig.ItemsSource=null;ig.ItemsSource=rows;
  };
  Action scan=()=>{showRows(loadDesktop());iStatus.Text=preview.Count==0?L10n.T("На рабочем столе не найдено ярлыков .lnk / .url.","No .lnk or .url shortcuts were found on the desktop."):L10n.T("Найдено: ","Found: ")+preview.Count+L10n.T(". Доступно к импорту: ",". Ready to import: ")+preview.Count(x=>x.CanImport)+".";};
  var iBar=new WrapPanel();
  iBar.Children.Add(OrganizerButton(L10n.T("Обновить список","Refresh list"),scan));
  iBar.Children.Add(OrganizerButton(L10n.T("Выбрать все","Select all"),()=>{if(preview==null)return;ig.CommitEdit();ig.CommitEdit(DataGridEditingUnit.Row,true);foreach(var row in preview)row.Include=row.CanImport;ig.Items.Refresh();}));
  iBar.Children.Add(OrganizerButton(L10n.T("Снять выбор","Clear selection"),()=>{if(preview==null)return;ig.CommitEdit();ig.CommitEdit(DataGridEditingUnit.Row,true);foreach(var row in preview)row.Include=false;ig.Items.Refresh();}));
  iBar.Children.Add(OrganizerButton(L10n.T("Импортировать отмеченные","Import selected"),()=>{
   if(preview==null)return;
   ig.CommitEdit();ig.CommitEdit(DataGridEditingUnit.Row,true);
   var res=ApplyDesktopImport(preview);
   scan();refreshManage();
   iStatus.Text=L10n.T("Добавлено: ","Added: ")+res.Added+L10n.T(". Повторы при импорте: ",". Duplicates: ")+res.Duplicates+L10n.T(". Изменились или не прочитаны: ",". Changed or unreadable: ")+res.Rejected+L10n.T(". Не хватило мест: ",". No room: ")+res.Overflow+L10n.T(". Оригиналы остались на рабочем столе.",". The originals are still on the desktop.");
  }));
  DockAt(import,OrganizerNote(L10n.T("Отметь ярлыки и проверь предложенные категории. DUGA копирует ярлыки, а не программы. Когда категория заполнена, создаётся её продолжение.","Select shortcuts and review the suggested categories. DUGA copies shortcuts, not apps. Full categories get a continuation group.")),Dock.Top);
  tabs.Items.Add(BuildBrokenShortcutTab(refreshManage));
  DockAt(import,iBar,Dock.Top);DockAt(import,iStatus,Dock.Bottom);import.Children.Add(ig);
  tabs.SelectionChanged+=(s,e)=>{if(e.Source==tabs&&tabs.SelectedItem==importTab){if(preview==null)scan();else showRows(preview);}};
  refreshManage();tabs.SelectedItem=showImport?importTab:manageTab;return w;
 }
 void OpenShortcutOrganizer(bool showImport){
  if(testMode||shortcutOrganizerOpen||exiting)return;
  bool previous=menuOpen;
  shortcutOrganizerOpen=true;menuOpen=true;closeTimer.Stop();hint.Visibility=Visibility.Collapsed;settingsClickEpoch++;SyncFocusBackdrop();SyncPopupInput();
  try{
   var w=BuildShortcutOrganizer(showImport,()=>PreviewDesktopLinks(new[]{
    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)}));
   w.Owner=this;w.Topmost=Topmost;w.ShowDialog();
  }finally{shortcutOrganizerOpen=false;menuOpen=previous;outsideSince=-1;SyncFocusBackdrop();SyncPopupInput();Schedule();QueueMask();}
 }
 static void CaptureOrganizer(FrameworkElement body,Brush background,string file,string suffix){
  var size=new Size(770,510);
  body.Measure(size);body.Arrange(new Rect(new Point(),size));body.UpdateLayout();
  var foreground=new RenderTargetBitmap(770,510,96,96,PixelFormats.Pbgra32);foreground.Render(body);
  var drawing=new DrawingVisual();
  using(var dc=drawing.RenderOpen()){dc.DrawRectangle(background,null,new Rect(new Point(),size));dc.DrawImage(foreground,new Rect(new Point(),size));}
  var bitmap=new RenderTargetBitmap(770,510,96,96,PixelFormats.Pbgra32);bitmap.Render(drawing);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
  using(var stream=File.Create(Path.Combine(Path.GetDirectoryName(file),Path.GetFileNameWithoutExtension(file)+suffix+".png")))png.Save(stream);
 }
 void TestDesktopOrganizer(string file){
  Collapse();labels.Clear();targets.Clear();branches.Clear();page=0;ClearShortcutUndo();
  var fixture=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)),"QA","DesktopImport-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(fixture);
  for(int i=0;i<17;i++)File.WriteAllText(Path.Combine(fixture,"Blender "+i+".url"),"[InternetShortcut]\r\nURL=https://example.test/"+i+"\r\n");
  File.Copy(Path.Combine(fixture,"Blender 0.url"),Path.Combine(fixture,"Blender 0 copy.url"),true);
  var official=PreviewDesktopLinks(new[]{fixture});
  Check(official.Count==18&&official.Count(x=>x.CanImport)==17&&official.All(x=>x.Category=="3D"),"preview deduplicates and suggests category without changing profile");
  Check(labels.Count==0&&official.All(x=>File.Exists(x.Source)),"preview leaves Desktop unchanged");
  var result=ApplyDesktopImport(official);
  Check(result.Added==17&&labels.SequenceEqual(new[]{"3D"})&&Links(0).Count==17,"17-item import stays in one paged category");
  Check(official.All(x=>File.Exists(x.Source))&&Links(0).All(x=>File.Exists(x.Target)&&Path.GetDirectoryName(x.Target)==testShortcutArchive),"originals and independent copies both survive");
  Check(BackupCodec.Stamp(StateDoc()).Elements("slot").Count()==1&&PreviewDesktopLinks(new[]{fixture}).All(x=>!x.CanImport),"backup and reimport preserve groups without duplicates");
  AddOrganizerCategory("Incoming",0);
  Links(1).Add(new Branch("Existing child","notepad.exe"));
  Check(BatchMoveOrganizer(OrganizerRows().Where(x=>x.Root==0&&x.Child>=0).Take(2),1)==L10n.T("Перенесено: 2.","Moved: 2.")&&Links(0).Count==15&&Links(1).Count==3,"bulk move preserves order and source counts");
  Check(UndoShortcutEdit()&&Links(0).Count==17,"undo reverts the whole move");
  Check(NameOrganizerCategory("Монтаж",1)==L10n.T("Категория переименована.","Category renamed.")&&labels[1]=="Монтаж"&&Links(1).Count==1,"rename preserves the category contents");
  int savedCount=Links(0).Count;
  while(Links(0).Count<WingLimit)Links(0).Add(new Branch("Capacity fixture","notepad.exe"));
  Check(BatchMoveOrganizer(OrganizerRows().Where(x=>x.Root==1&&x.Child>=0),0).Contains(L10n.T("не хватает","is full"))&&Links(1).Count==1,"full group rejects without data loss");
  Links(0).RemoveRange(savedCount,Links(0).Count-savedCount);
  var actualLink=Environment.GetEnvironmentVariable("DUGA_DROP_TEST_LINK");
  bool realLink=!String.IsNullOrEmpty(actualLink)&&File.Exists(actualLink);
  var fresh=Path.Combine(fixture,realLink?"DaVinci Resolve.lnk":"DaVinci Resolve.url");
  if(realLink)File.Copy(actualLink,fresh);else File.WriteAllText(fresh,"[InternetShortcut]\r\nURL=https://example.test/resolve\r\n");
  var w=BuildShortcutOrganizer(true,()=>PreviewDesktopLinks(new[]{fixture}));
  var shell=(DockPanel)w.Content;
  var tabs=shell.Children.OfType<TabControl>().Single();
  var import=(DockPanel)((TabItem)tabs.Items[1]).Content;
  var grid=import.Children.OfType<DataGrid>().Single();
  Check(grid.Items.Cast<ImportRow>().Any(r=>r.Name=="DaVinci Resolve"&&r.Include&&r.Category==L10n.T("Фото и видео","Photo & Video")),"visible import grid has working suggestion and checkbox state");
  CaptureOrganizer(shell,w.Background,file,"-Import");
  var importButton=import.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single(b=>Equals(b.Content,L10n.T("Импортировать отмеченные","Import selected")));
  importButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  int imported=ExactCategory(L10n.T("Фото и видео","Photo & Video"));
  Check(imported>=0&&File.Exists(fresh)&&File.ReadAllBytes(fresh).SequenceEqual(File.ReadAllBytes(Links(imported)[0].Target)),"UI imports an independent exact shortcut copy and leaves the original");
  tabs.SelectedIndex=0;
  var manage=(DockPanel)((TabItem)tabs.Items[0]).Content;
  var management=manage.Children.OfType<DataGrid>().Single();
  CaptureOrganizer(shell,w.Background,file,"-Organizer");
  var bar=manage.Children.OfType<WrapPanel>().First();
  var destination=bar.Children.OfType<ComboBox>().Single();
  destination.SelectedItem=destination.Items.Cast<OrganizerCategory>().Single(q=>q.Root==1);
  foreach(var row in management.Items.Cast<ManageRow>().Where(q=>q.Root==0&&q.Child>=0).Take(2))management.SelectedItems.Add(row);
  int selectedCount=management.SelectedItems.Count;
  Check(bar.Children.OfType<Button>().Count(b=>Equals(b.Content,L10n.T("Изменить значок…","Change icon…")))==1,"one Change icon action in shortcut management");
  bar.Children.OfType<Button>().Single(b=>Equals(b.Content,L10n.T("Перенести выбранное","Move selected"))).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(Links(0).Count==15&&Links(1).Count==3,"UI selection moves two rows together to the selected category: selected="+selectedCount+" source="+Links(0).Count+" destination="+Links(1).Count+" status="+manage.Children.OfType<TextBlock>().Last().Text);
  var demo=Path.Combine(fixture,"Demo");Directory.CreateDirectory(demo);
  var titles=new[]{"Audacity","DaVinci Resolve Studio","Blender","Firefox","Windows Terminal"};
  for(int i=0;i<titles.Length;i++)File.WriteAllText(Path.Combine(demo,titles[i]+".url"),"[InternetShortcut]\r\nURL=https://example.test/public-demo-"+i+"\r\n");
  var publicDemo=BuildShortcutOrganizer(true,()=>PreviewDesktopLinks(new[]{demo}));
  CaptureOrganizer((DockPanel)publicDemo.Content,publicDemo.Background,file,"-PublicImport");
  publicDemo.Close();
  w.Close();
 }
}
}
