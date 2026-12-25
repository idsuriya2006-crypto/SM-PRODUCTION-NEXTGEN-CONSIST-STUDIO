using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;

namespace SMProduction.ConsistStudio;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly Label status = new();
    private readonly Label counts = new();
    private readonly ListView consists = new();
    private readonly ListView stock = new();
    private readonly TextBox preview = new();
    private string? trainsRoot;
    private readonly Dictionary<string,string> stockByName = new(StringComparer.OrdinalIgnoreCase);

    public MainForm()
    {
        Text = "SM PRODUCTION | NEXTGEN CONSIST STUDIO";
        MinimumSize = new Size(1100, 700);
        Size = new Size(1400, 850);
        BackColor = Color.FromArgb(18, 21, 28);
        ForeColor = Color.Gainsboro;
        Font = new Font("Segoe UI", 9F);
        BuildUi();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock=DockStyle.Top, Height=86, BackColor=Color.FromArgb(25,30,40), Padding=new Padding(22,12,18,8) };
        var title = new Label { Text="SM PRODUCTION", ForeColor=Color.White, Font=new Font("Segoe UI",17,FontStyle.Bold), AutoSize=true, Location=new Point(20,10) };
        var subtitle = new Label { Text="NEXTGEN CONSIST STUDIO  •  MSTS DESKTOP EDITION", ForeColor=Color.FromArgb(220,75,75), Font=new Font("Segoe UI",9,FontStyle.Bold), AutoSize=true, Location=new Point(22,48) };
        header.Controls.Add(title); header.Controls.Add(subtitle); Controls.Add(header);

        var top = new FlowLayoutPanel { Dock=DockStyle.Top, Height=58, Padding=new Padding(18,10,10,5), BackColor=Color.FromArgb(31,36,47), WrapContents=false };
        var choose = MakeButton("SELECT MSTS TRAINS FOLDER", Color.FromArgb(174,45,55), 230);
        choose.Click += (_,_) => ChooseAndScan();
        var rescan = MakeButton("RESCAN", Color.FromArgb(55,65,82), 110);
        rescan.Click += (_,_) => { if(trainsRoot!=null) Scan(trainsRoot); };
        top.Controls.Add(choose); top.Controls.Add(rescan);
        counts.AutoSize=true; counts.Padding=new Padding(18,9,0,0); counts.Font=new Font("Segoe UI",10,FontStyle.Bold); counts.Text="No folder scanned";
        top.Controls.Add(counts); Controls.Add(top);

        var split = new SplitContainer { Dock=DockStyle.Fill, SplitterDistance=690, BackColor=BackColor, Padding=new Padding(12) };
        consists.Dock=DockStyle.Fill; consists.View=View.Details; consists.FullRowSelect=true; consists.GridLines=true;
        consists.Columns.Add("Consist file",280); consists.Columns.Add("Stock references",130); consists.Columns.Add("Status",130);
        StyleList(consists); consists.SelectedIndexChanged += (_,_) => ShowSelectedConsist();
        var leftPanel = new Panel { Dock=DockStyle.Fill, Padding=new Padding(12) };
        leftPanel.Controls.Add(consists);
        var leftTitle = new Label { Text="CONSISTS", Dock=DockStyle.Top, Height=30, ForeColor=Color.White, Font=new Font("Segoe UI",11,FontStyle.Bold) };
        leftPanel.Controls.Add(leftTitle); split.Panel1.Controls.Add(leftPanel);

        var right = new SplitContainer { Dock=DockStyle.Fill, Orientation=Orientation.Horizontal, SplitterDistance=300 };
        var stockPanel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(10)};
        stock.Dock=DockStyle.Fill; stock.View=View.Details; stock.FullRowSelect=true; stock.GridLines=true;
        stock.Columns.Add("Trainset stock file",300); stock.Columns.Add("Type",90); StyleList(stock);
        stockPanel.Controls.Add(stock); stockPanel.Controls.Add(new Label{Text="TRAINSET STOCK",Dock=DockStyle.Top,Height=28,ForeColor=Color.White,Font=new Font("Segoe UI",11,FontStyle.Bold)});
        right.Panel1.Controls.Add(stockPanel);
        var previewPanel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(10)};
        preview.Dock=DockStyle.Fill; preview.Multiline=true; preview.ReadOnly=true; preview.ScrollBars=ScrollBars.Both; preview.BackColor=Color.FromArgb(12,15,20); preview.ForeColor=Color.Gainsboro; preview.Font=new Font("Consolas",9);
        previewPanel.Controls.Add(preview); previewPanel.Controls.Add(new Label{Text="CONSIST PREVIEW",Dock=DockStyle.Top,Height=28,ForeColor=Color.White,Font=new Font("Segoe UI",11,FontStyle.Bold)});
        right.Panel2.Controls.Add(previewPanel); split.Panel2.Controls.Add(right); Controls.Add(split);

        status.Dock=DockStyle.Bottom; status.Height=28; status.Padding=new Padding(12,5,0,0); status.BackColor=Color.FromArgb(31,36,47); status.Text="Ready • Select the MSTS TRAINS folder to scan all consists and nested trainset folders."; Controls.Add(status);
    }

    private Button MakeButton(string text, Color color, int width) => new(){Text=text,Width=width,Height=34,FlatStyle=FlatStyle.Flat,BackColor=color,ForeColor=Color.White,Font=new Font("Segoe UI",9,FontStyle.Bold),Margin=new Padding(0,0,10,0),Cursor=Cursors.Hand};
    private void StyleList(ListView v){v.BackColor=Color.FromArgb(24,28,37);v.ForeColor=Color.Gainsboro;v.BorderStyle=BorderStyle.None;}

    private void ChooseAndScan()
    {
        using var dlg=new FolderBrowserDialog{Description="Select the MSTS TRAINS folder (the folder containing CONSISTS and TRAINSET).",UseDescriptionForTitle=true,ShowNewFolderButton=false};
        if(dlg.ShowDialog(this)==DialogResult.OK) Scan(dlg.SelectedPath);
    }

    private void Scan(string selected)
    {
        try
        {
            var root=selected;
            if(Path.GetFileName(root).Equals("MSTS",StringComparison.OrdinalIgnoreCase) || Path.GetFileName(root).Equals("Train Simulator",StringComparison.OrdinalIgnoreCase))
                root=Path.Combine(root,"TRAINS");
            if(!Directory.Exists(root)) throw new DirectoryNotFoundException("Selected folder does not exist.");
            var consistsDir=Path.Combine(root,"CONSISTS"); var trainsetDir=Path.Combine(root,"TRAINSET");
            if(!Directory.Exists(consistsDir) || !Directory.Exists(trainsetDir))
                throw new DirectoryNotFoundException("Select the TRAINS folder that contains both CONSISTS and TRAINSET folders.");
            trainsRoot=root; consists.Items.Clear(); stock.Items.Clear(); stockByName.Clear();
            var stockFiles=Directory.EnumerateFiles(trainsetDir,"*",SearchOption.AllDirectories)
                .Where(f=>Path.GetExtension(f).Equals(".eng",StringComparison.OrdinalIgnoreCase)||Path.GetExtension(f).Equals(".wag",StringComparison.OrdinalIgnoreCase)).ToList();
            foreach(var f in stockFiles){var name=Path.GetFileName(f);stockByName[name]=f;var item=new ListViewItem(name);item.SubItems.Add(Path.GetExtension(f).TrimStart('.').ToUpperInvariant());item.Tag=f;stock.Items.Add(item);}
            var conFiles=Directory.EnumerateFiles(consistsDir,"*.con",SearchOption.AllDirectories).ToList();
            int broken=0;
            foreach(var f in conFiles)
            {
                string text=File.ReadAllText(f); var refs=Regex.Matches(text,"[\"']([^\"']+\\.(?:eng|wag))[\"']",RegexOptions.IgnoreCase).Select(m=>m.Groups[1].Value).ToList();
                int missing=refs.Count(r=>!stockByName.ContainsKey(Path.GetFileName(r)));
                if(missing>0) broken++;
                var item=new ListViewItem(Path.GetRelativePath(consistsDir,f)); item.SubItems.Add(refs.Count.ToString()); item.SubItems.Add(missing==0?"OK":$"MISSING: {missing}"); item.Tag=f; consists.Items.Add(item);
            }
            counts.Text=$"{conFiles.Count} Consists  •  {stockFiles.Count} Stock  •  {broken} Broken";
            status.Text=$"Scanned: {root}";
        }
        catch(Exception ex){MessageBox.Show(this,ex.Message,"MSTS folder scan",MessageBoxButtons.OK,MessageBoxIcon.Warning);status.Text="Scan could not complete.";}
    }

    private void ShowSelectedConsist()
    {
        if(consists.SelectedItems.Count==0)return;
        var path=consists.SelectedItems[0].Tag as string;
        if(path==null)return;
        try{preview.Text=File.ReadAllText(path);}catch(Exception ex){preview.Text=ex.Message;}
    }
}