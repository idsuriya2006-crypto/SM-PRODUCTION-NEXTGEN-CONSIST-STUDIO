using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;

namespace SMProduction.ConsistStudio;

internal static class Program
{
    [STAThread] static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new StudioForm());
    }
}

internal sealed class StudioForm : Form
{
    readonly ListView conList = new();
    readonly ListView stockList = new();
    readonly TextBox conView = new();
    readonly TextBox mapBox = new();
    readonly TextBox report = new();
    readonly Label state = new();
    string? trains, conDir, stockDir;
    readonly List<string> conFiles = new();
    readonly HashSet<string> stockNames = new(StringComparer.OrdinalIgnoreCase);

    public StudioForm()
    {
        Text = "SM PRODUCTION | NEXTGEN CONSIST STUDIO";
        Size = new Size(1420, 880); MinimumSize = new Size(1080, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15,19,25); ForeColor = Color.Gainsboro;
        Font = new Font("Segoe UI", 9);
        Build();
    }

    Button Btn(string t, int w, Color c, Action click)
    {
        var b = new Button { Text=t, Width=w, Height=36, BackColor=c, ForeColor=Color.White,
            FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI",9,FontStyle.Bold), Margin=new Padding(4) };
        b.Click += (_,_) => click(); return b;
    }

    void Build()
    {
        var head = new Panel { Dock=DockStyle.Top, Height=82, BackColor=Color.FromArgb(25,32,42) };
        head.Controls.Add(new Label { Text="SM PRODUCTION", AutoSize=true, Location=new Point(22,10),
            ForeColor=Color.White, Font=new Font("Segoe UI",19,FontStyle.Bold) });
        head.Controls.Add(new Label { Text="NEXTGEN CONSIST STUDIO  •  MSTS WINDOWS DESKTOP",
            AutoSize=true, Location=new Point(24,51), ForeColor=Color.FromArgb(65,211,151),
            Font=new Font("Segoe UI",9,FontStyle.Bold) });
        Controls.Add(head);

        var bar = new FlowLayoutPanel { Dock=DockStyle.Top, Height=56, BackColor=Color.FromArgb(31,39,51), Padding=new Padding(12,8,8,4), WrapContents=false };
        bar.Controls.Add(Btn("SELECT MSTS FOLDER",190,Color.FromArgb(24,130,91),Choose));
        bar.Controls.Add(Btn("RESCAN",100,Color.FromArgb(60,75,92),()=>{if(trains!=null) Scan(trains);}));
        state.AutoSize=true; state.Padding=new Padding(16,10,0,0); state.Text="Choose MSTS folder"; state.ForeColor=Color.FromArgb(65,211,151);
        bar.Controls.Add(state); Controls.Add(bar);

        var tabs = new TabControl { Dock=DockStyle.Fill };
        tabs.TabPages.Add(ScannerTab()); tabs.TabPages.Add(ReplaceTab()); tabs.TabPages.Add(EditorTab()); tabs.TabPages.Add(AboutTab());
        Controls.Add(tabs);
        var foot=new Label { Dock=DockStyle.Bottom, Height=26, BackColor=Color.FromArgb(31,39,51), Padding=new Padding(10,5,0,0), Text="SM PRODUCTION • Automatic timestamped backups before every .con change" };
        Controls.Add(foot);
    }

    TabPage Page(string title)=>new(title){BackColor=Color.FromArgb(15,19,25),ForeColor=Color.Gainsboro,Padding=new Padding(10)};
    Control PanelWithTitle(string title,Control child)
    {
        var p=new Panel{Dock=DockStyle.Fill,Padding=new Padding(8)};
        child.Dock=DockStyle.Fill;p.Controls.Add(child);
        p.Controls.Add(new Label{Text=title,Dock=DockStyle.Top,Height=28,ForeColor=Color.FromArgb(65,211,151),Font=new Font("Segoe UI",10,FontStyle.Bold)});
        return p;
    }
    void StyleList(ListView v){v.Dock=DockStyle.Fill;v.View=View.Details;v.FullRowSelect=true;v.GridLines=true;v.BackColor=Color.FromArgb(24,30,39);v.ForeColor=Color.Gainsboro;v.BorderStyle=BorderStyle.None;}

    TabPage ScannerTab()
    {
        var p=Page("STOCK SCANNER");
        var split=new SplitContainer{Dock=DockStyle.Fill,SplitterDistance=650};
        StyleList(conList);conList.Columns.Add("Consist",310);conList.Columns.Add("Refs",80);conList.Columns.Add("Validation",140);
        conList.SelectedIndexChanged+=(_,_)=>ShowCon();
        StyleList(stockList);stockList.Columns.Add("Stock file",260);stockList.Columns.Add("Type",80);stockList.Columns.Add("Folder",280);
        split.Panel1.Controls.Add(PanelWithTitle("CONSISTS (.con)",conList));
        split.Panel2.Controls.Add(PanelWithTitle("TRAINSET STOCK (.eng / .wag)",stockList));
        p.Controls.Add(split);return p;
    }

    TabPage ReplaceTab()
    {
        var p=Page("ONE-CLICK REPLACE");
        p.Controls.Add(new Label{Text="Bulk replace stock references in every scanned .con file. One mapping per line: OLD_NAME = NEW_NAME. Use names without .eng/.wag extension.",Dock=DockStyle.Top,Height=42,ForeColor=Color.Silver});
        mapBox.Dock=DockStyle.Top;mapBox.Height=125;mapBox.Multiline=true;mapBox.ScrollBars=ScrollBars.Vertical;
        mapBox.Font=new Font("Consolas",10);mapBox.BackColor=Color.FromArgb(24,30,39);mapBox.ForeColor=Color.White;
        mapBox.Text="# Example\r\nold_loco = new_loco\r\nold_wagon = new_wagon";
        p.Controls.Add(mapBox);
        var actions=new FlowLayoutPanel{Dock=DockStyle.Top,Height=52};
        actions.Controls.Add(Btn("PREVIEW CHANGES",170,Color.FromArgb(60,85,110),Preview));
        actions.Controls.Add(Btn("REPLACE ALL — ONE CLICK",230,Color.FromArgb(24,130,91),ApplyAll));
        actions.Controls.Add(Btn("REPLACE FULL CONSIST",210,Color.FromArgb(145,90,36),ReplaceFull));
        p.Controls.Add(actions);
        report.Dock=DockStyle.Fill;report.Multiline=true;report.ReadOnly=true;report.ScrollBars=ScrollBars.Both;
        report.Font=new Font("Consolas",9);report.BackColor=Color.FromArgb(10,14,19);report.ForeColor=Color.FromArgb(176,218,196);
        p.Controls.Add(report);return p;
    }

    TabPage EditorTab()
    {
        var p=Page("CONSIST VIEWER");
        p.Controls.Add(new Label{Text="Select a consist in the Stock Scanner tab to view its contents.",Dock=DockStyle.Top,Height=30,ForeColor=Color.Silver});
        conView.Dock=DockStyle.Fill;conView.Multiline=true;conView.ReadOnly=true;conView.ScrollBars=ScrollBars.Both;
        conView.Font=new Font("Consolas",10);conView.BackColor=Color.FromArgb(10,14,19);conView.ForeColor=Color.Gainsboro;
        p.Controls.Add(conView);return p;
    }

    TabPage AboutTab()
    {
        var p=Page("ABOUT");
        p.Controls.Add(new Label{Dock=DockStyle.Fill,ForeColor=Color.Gainsboro,Font=new Font("Segoe UI",11),
            Text="SM PRODUCTION NEXTGEN CONSIST STUDIO\r\n\r\n• Recursive MSTS TRAINS scanner\r\n• Engine / Wagon stock inventory\r\n• .con list, viewer and missing-stock check\r\n• Preview and bulk one-click stock replacement\r\n• Full consist file replacement from another .con\r\n• Timestamped backup before every write\r\n\r\nIMPORTANT: This build does not yet render native MSTS .s/.sd 3D geometry. A true 3D viewer needs a dedicated MSTS shape parser and renderer; this feature is not falsely labelled as complete. Always test on a copied MSTS installation."});
        return p;
    }

    void Choose()
    {
        using var d=new FolderBrowserDialog{Description="Choose MSTS main folder or its TRAINS folder",UseDescriptionForTitle=true};
        if(d.ShowDialog(this)==DialogResult.OK)Scan(d.SelectedPath);
    }

    void Scan(string selected)
    {
        try
        {
            var root=selected;
            if(Path.GetFileName(root).Equals("MSTS",StringComparison.OrdinalIgnoreCase)||Path.GetFileName(root).Equals("Train Simulator",StringComparison.OrdinalIgnoreCase))root=Path.Combine(root,"TRAINS");
            trains=Path.GetFileName(root).Equals("TRAINS",StringComparison.OrdinalIgnoreCase)?root:Path.Combine(root,"TRAINS");
            conDir=Path.Combine(trains,"CONSISTS");stockDir=Path.Combine(trains,"TRAINSET");
            if(!Directory.Exists(conDir)||!Directory.Exists(stockDir))throw new DirectoryNotFoundException("Could not find TRAINS\\CONSISTS and TRAINS\\TRAINSET. Choose the MSTS main folder or TRAINS folder.");
            conList.Items.Clear();stockList.Items.Clear();conFiles.Clear();stockNames.Clear();
            var sf=Directory.EnumerateFiles(stockDir,"*",SearchOption.AllDirectories).Where(IsStock).ToList();
            foreach(var f in sf){var n=Path.GetFileNameWithoutExtension(f);stockNames.Add(n);var row=new ListViewItem(Path.GetFileName(f));row.SubItems.Add(Path.GetExtension(f).TrimStart('.').ToUpperInvariant());row.SubItems.Add(Path.GetRelativePath(stockDir,Path.GetDirectoryName(f)!));stockList.Items.Add(row);}
            var cf=Directory.EnumerateFiles(conDir,"*.con",SearchOption.AllDirectories).ToList();int broken=0;
            foreach(var f in cf){var refs=GetRefs(ReadText(f));var missing=refs.Where(x=>!stockNames.Contains(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(missing.Count>0)broken++;conFiles.Add(f);var row=new ListViewItem(Path.GetRelativePath(conDir,f));row.SubItems.Add(refs.Count.ToString());row.SubItems.Add(missing.Count==0?"OK":"MISSING "+missing.Count);row.Tag=f;conList.Items.Add(row);}
            state.Text=$"Scan complete  |  {cf.Count} consists  |  {sf.Count} stock  |  {broken} broken";
        }
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Scan error",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }

    static bool IsStock(string f)=>Path.GetExtension(f).Equals(".eng",StringComparison.OrdinalIgnoreCase)||Path.GetExtension(f).Equals(".wag",StringComparison.OrdinalIgnoreCase);
    static string ReadText(string f)=>File.ReadAllText(f,Encoding.Latin1);
    static List<string> GetRefs(string s)
    {
        var rx=new Regex(@"\b(?:Engine|Wagon)\s*\(\s*[""']?(?<n>[^()\s""']+)",RegexOptions.IgnoreCase);
        return rx.Matches(s).Select(m=>Path.GetFileNameWithoutExtension(m.Groups["n"].Value)).ToList();
    }
    void ShowCon(){if(conList.SelectedItems.Count==0)return;try{conView.Text=ReadText((string)conList.SelectedItems[0].Tag!);}catch(Exception e){conView.Text=e.Message;}}

    List<(string Old,string New)> ParseMap()
    {
        var result=new List<(string Old,string New)>();int lineNo=0;
        foreach(var raw in mapBox.Lines){lineNo++;var line=raw.Trim();if(line.Length==0||line.StartsWith("#"))continue;var a=line.Split('=',2);
            if(a.Length!=2||a.Any(string.IsNullOrWhiteSpace))throw new InvalidOperationException($"Line {lineNo}: use OLD_NAME = NEW_NAME");
            var old=Path.GetFileNameWithoutExtension(a[0].Trim());var newer=Path.GetFileNameWithoutExtension(a[1].Trim());
            if(!stockNames.Contains(newer))throw new InvalidOperationException($"New stock '{newer}' is not installed in TRAINSET.");
            if(!old.Equals(newer,StringComparison.OrdinalIgnoreCase))result.Add((old,newer));
        }
        if(result.Count==0)throw new InvalidOperationException("Enter at least one valid replacement mapping.");
        if(result.Select(x=>x.Old).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=result.Count)throw new InvalidOperationException("Duplicate OLD_NAME mapping.");
        return result;
    }

    static (string Text,int Count) Transform(string input,List<(string Old,string New)> map)
    {
        int count=0;var output=input;
        foreach(var pair in map)
        {
            var rx=new Regex(@"(?<h>\b(?:Engine|Wagon)\s*\(\s*)(?<q>[""']?)(?<n>"+Regex.Escape(pair.Old)+@")(?<t>\s*\))",RegexOptions.IgnoreCase);
            output=rx.Replace(output,m=>{count++;return m.Groups["h"].Value+m.Groups["q"].Value+pair.New+m.Groups["t"].Value;});
        }
        return(output,count);
    }

    List<(string Path,string Data,int Hits)> Plan(List<(string Old,string New)> map)
    {
        var list=new List<(string,string,int)>();
        foreach(var f in conFiles){var (s,n)=Transform(ReadText(f),map);if(n>0)list.Add((f,s,n));}
        return list;
    }

    void Preview()
    {
        try{EnsureScanned();var p=Plan(ParseMap());report.Text=$"PREVIEW ONLY — no files changed\r\nAffected files: {p.Count}\r\nReferences: {p.Sum(x=>x.Hits)}\r\n\r\n"+string.Join("\r\n",p.Select(x=>$"{Path.GetFileName(x.Path)} — {x.Hits} reference(s)"));if(p.Count==0)report.AppendText("No matching Engine/Wagon references.");}
        catch(Exception e){MessageBox.Show(this,e.Message,"Preview",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }

    void ApplyAll()
    {
        try{EnsureScanned();var p=Plan(ParseMap());if(p.Count==0){MessageBox.Show(this,"No matching references found.");return;}
            if(MessageBox.Show(this,$"Replace {p.Sum(x=>x.Hits)} stock references in {p.Count} consist files?\r\nA backup will be created first.","Confirm replace all",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            var backup=BackupFolder();foreach(var x in p)SaveWithBackup(x.Path,x.Data,backup);
            report.Text=$"SUCCESS\r\nFiles updated: {p.Count}\r\nReferences replaced: {p.Sum(x=>x.Hits)}\r\nBackup: {backup}";
            Scan(trains!);MessageBox.Show(this,$"All replacements saved.\r\nBackup folder:\r\n{backup}","SM PRODUCTION",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception e){MessageBox.Show(this,e.Message,"Replace failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    void ReplaceFull()
    {
        try{EnsureScanned();if(conList.SelectedItems.Count==0)throw new InvalidOperationException("Select a consist in the Stock Scanner tab first.");
            using var d=new OpenFileDialog{Title="Choose replacement consist",Filter="MSTS consist (*.con)|*.con"};
            if(d.ShowDialog(this)!=DialogResult.OK)return;var incoming=ReadText(d.FileName);var missing=GetRefs(incoming).Where(x=>!stockNames.Contains(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(missing.Count>0)throw new InvalidOperationException("Replacement consist has stock missing from TRAINSET: "+string.Join(", ",missing));
            var target=(string)conList.SelectedItems[0].Tag!;
            if(MessageBox.Show(this,$"Replace selected consist file with:\r\n{d.FileName}\r\n\r\nTarget:\r\n{target}","Confirm full consist replace",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            var backup=BackupFolder();SaveWithBackup(target,incoming,backup);report.Text=$"Full consist replaced.\r\nBackup: {backup}";Scan(trains!);
        }catch(Exception e){MessageBox.Show(this,e.Message,"Full consist replace",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    void EnsureScanned(){if(trains==null||conDir==null||!Directory.Exists(conDir))throw new InvalidOperationException("Scan MSTS folder first.");}
    string BackupFolder(){var p=Path.Combine(conDir!,"_SM_PRODUCTION_BACKUP_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));Directory.CreateDirectory(p);return p;}
    void SaveWithBackup(string target,string data,string backupRoot)
    {
        var backup=Path.Combine(backupRoot,Path.GetRelativePath(conDir!,target));Directory.CreateDirectory(Path.GetDirectoryName(backup)!);File.Copy(target,backup,true);
        var temp=target+".sm_tmp";File.WriteAllText(temp,data,Encoding.Latin1);File.Move(temp,target,true);
    }
}