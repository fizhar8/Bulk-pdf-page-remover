using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PdfPageRemover
{
    public class MainForm : Form
    {
        // Styling Constants
        private static readonly Color ColorBg = Color.FromArgb(18, 18, 20);       // Sleek dark grey
        private static readonly Color ColorCard = Color.FromArgb(28, 28, 32);     // Card background
        private static readonly Color ColorAccent = Color.FromArgb(99, 102, 241);  // Indigo Accent
        private static readonly Color ColorAccentHover = Color.FromArgb(79, 70, 229);
        private static readonly Color ColorText = Color.FromArgb(243, 244, 246);  // Light grey text
        private static readonly Color ColorTextMuted = Color.FromArgb(156, 163, 175);
        private static readonly Color ColorSuccess = Color.FromArgb(16, 185, 129); // Emerald
        private static readonly Color ColorError = Color.FromArgb(239, 68, 68);    // Rose
        private static readonly Color ColorBorder = Color.FromArgb(55, 65, 81);

        // GUI State
        private bool _isBatchMode = false;
        private string _selectedSingleFile = "";
        private string _selectedBatchFolder = "";
        private List<string> _droppedFilesList = new List<string>(); // Used if user drops multiple files

        // UI Components
        private Panel _panelHeader;
        private Label _lblTitle;
        private Label _lblSubtitle;
        
        private Panel _panelTabs;
        private Button _btnTabSingle;
        private Button _btnTabBatch;
        
        private Panel _panelContent;
        
        // Single Mode Controls
        private Panel _panelSingle;
        private Panel _panelDragDrop;
        private Label _lblDragDrop;
        private Button _btnBrowseSingle;
        private Label _lblSelectedFile;
        private TextBox _txtPagesSingle;
        
        // Batch Mode Controls
        private Panel _panelBatch;
        private Button _btnBrowseBatch;
        private Label _lblSelectedFolder;
        private TextBox _txtPagesBatch;
        private CheckBox _chkSubdirs;
        
        // Logger & Progress
        private TextBox _txtLog;
        private ProgressBar _progressBar;
        private Button _btnProcess;

        public MainForm()
        {
            InitializeComponents();
            SwitchMode(false); // Start in Single mode
            Log("Application initialized. Ready.");
        }

        private void InitializeComponents()
        {
            // Form setup
            this.Text = "PDF Page Remover";
            this.Size = new Size(760, 650);
            this.MinimumSize = new Size(760, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ColorBg;
            this.ForeColor = ColorText;
            this.Font = new Font("Segoe UI", 9.5F);

            // 1. Header Panel
            _panelHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 75,
                BackColor = ColorCard,
                Padding = new Padding(20, 12, 20, 12)
            };
            
            _lblTitle = new Label
            {
                Text = "PDF Page Remover",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = ColorText,
                AutoSize = true,
                Location = new Point(16, 10)
            };
            
            _lblSubtitle = new Label
            {
                Text = "Delete specified pages from PDF documents in-place (overwrites original files)",
                Font = new Font("Segoe UI", 9F),
                ForeColor = ColorTextMuted,
                AutoSize = true,
                Location = new Point(18, 40)
            };
            
            _panelHeader.Controls.Add(_lblTitle);
            _panelHeader.Controls.Add(_lblSubtitle);

            // 2. Tab Navigation Panel
            _panelTabs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 45,
                BackColor = ColorBg,
                Padding = new Padding(20, 5, 20, 5)
            };

            _btnTabSingle = new Button
            {
                Text = "Single File Mode",
                Width = 150,
                Height = 35,
                Location = new Point(20, 5),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnTabSingle.FlatAppearance.BorderSize = 0;
            _btnTabSingle.Click += (s, e) => SwitchMode(false);

            _btnTabBatch = new Button
            {
                Text = "Batch Folder Mode",
                Width = 150,
                Height = 35,
                Location = new Point(175, 5),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnTabBatch.FlatAppearance.BorderSize = 0;
            _btnTabBatch.Click += (s, e) => SwitchMode(true);

            _panelTabs.Controls.Add(_btnTabSingle);
            _panelTabs.Controls.Add(_btnTabBatch);

            // 3. Content Panel (Switchable area)
            _panelContent = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 5, 20, 5)
            };

            // --- Single Mode Panel ---
            _panelSingle = new Panel { Dock = DockStyle.Fill, Visible = true };
            
            _panelDragDrop = new Panel
            {
                Size = new Size(700, 140),
                Location = new Point(0, 10),
                BackColor = ColorCard,
                BorderStyle = BorderStyle.FixedSingle,
                AllowDrop = true
            };
            _panelDragDrop.DragEnter += PanelDragDrop_DragEnter;
            _panelDragDrop.DragLeave += (s, e) => _panelDragDrop.BackColor = ColorCard;
            _panelDragDrop.DragDrop += PanelDragDrop_DragDrop;
            _panelDragDrop.Click += (s, e) => BrowseSingleFile();

            _lblDragDrop = new Label
            {
                Text = "Drag & Drop PDF file here or click to browse",
                ForeColor = ColorTextMuted,
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand
            };
            _lblDragDrop.Click += (s, e) => BrowseSingleFile();
            _panelDragDrop.Controls.Add(_lblDragDrop);

            _lblSelectedFile = new Label
            {
                Text = "No file selected",
                ForeColor = ColorTextMuted,
                Location = new Point(5, 160),
                Width = 550,
                AutoEllipsis = true
            };

            _btnBrowseSingle = new Button
            {
                Text = "Browse PDF...",
                Location = new Point(570, 155),
                Width = 130,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = ColorCard,
                ForeColor = ColorText,
                Cursor = Cursors.Hand
            };
            _btnBrowseSingle.FlatAppearance.BorderColor = ColorBorder;
            _btnBrowseSingle.Click += (s, e) => BrowseSingleFile();

            Label lblPagesSingle = new Label
            {
                Text = "Pages to remove (e.g. 1, 3-5, last):",
                Location = new Point(5, 195),
                Width = 300,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            _txtPagesSingle = new TextBox
            {
                Location = new Point(5, 220),
                Width = 695,
                Height = 25,
                BackColor = ColorCard,
                ForeColor = ColorText,
                BorderStyle = BorderStyle.FixedSingle
            };

            _panelSingle.Controls.Add(_panelDragDrop);
            _panelSingle.Controls.Add(_lblSelectedFile);
            _panelSingle.Controls.Add(_btnBrowseSingle);
            _panelSingle.Controls.Add(lblPagesSingle);
            _panelSingle.Controls.Add(_txtPagesSingle);

            // --- Batch Mode Panel ---
            _panelBatch = new Panel { Dock = DockStyle.Fill, Visible = false };

            _btnBrowseBatch = new Button
            {
                Text = "Select Folder...",
                Location = new Point(5, 15),
                Width = 150,
                Height = 35,
                FlatStyle = FlatStyle.Flat,
                BackColor = ColorAccent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnBrowseBatch.FlatAppearance.BorderSize = 0;
            _btnBrowseBatch.Click += (s, e) => BrowseBatchFolder();

            _lblSelectedFolder = new Label
            {
                Text = "No folder selected. Drag and drop multiple PDF files or choose a folder.",
                ForeColor = ColorTextMuted,
                Location = new Point(170, 20),
                Width = 530,
                AutoEllipsis = true
            };

            _chkSubdirs = new CheckBox
            {
                Text = "Include subdirectories recursively",
                Location = new Point(5, 65),
                Width = 300,
                ForeColor = ColorText
            };

            Label lblPagesBatch = new Label
            {
                Text = "Pages to remove (e.g. 1, 3-5, last):",
                Location = new Point(5, 105),
                Width = 300,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            _txtPagesBatch = new TextBox
            {
                Location = new Point(5, 130),
                Width = 695,
                Height = 25,
                BackColor = ColorCard,
                ForeColor = ColorText,
                BorderStyle = BorderStyle.FixedSingle
            };

            _panelBatch.Controls.Add(_btnBrowseBatch);
            _panelBatch.Controls.Add(_lblSelectedFolder);
            _panelBatch.Controls.Add(_chkSubdirs);
            _panelBatch.Controls.Add(lblPagesBatch);
            _panelBatch.Controls.Add(_txtPagesBatch);

            // Assemble switchable content
            _panelContent.Controls.Add(_panelSingle);
            _panelContent.Controls.Add(_panelBatch);

            // 4. Bottom Controls Panel (Logger, Progress, Button)
            Panel panelBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 260,
                Padding = new Padding(20, 5, 20, 20)
            };

            Label lblLog = new Label
            {
                Text = "Activity Logs:",
                Location = new Point(20, 5),
                Width = 100,
                ForeColor = ColorTextMuted
            };

            _txtLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(20, 25),
                Size = new Size(700, 130),
                BackColor = Color.FromArgb(12, 12, 14),
                ForeColor = Color.FromArgb(229, 231, 235),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9F)
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(20, 168),
                Size = new Size(700, 15),
                Style = ProgressBarStyle.Continuous
            };

            _btnProcess = new Button
            {
                Text = "Process & Overwrite PDF(s)",
                Size = new Size(240, 42),
                Location = new Point(480, 195),
                FlatStyle = FlatStyle.Flat,
                BackColor = ColorAccent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnProcess.FlatAppearance.BorderSize = 0;
            _btnProcess.Click += async (s, e) => await StartProcessing();

            panelBottom.Controls.Add(lblLog);
            panelBottom.Controls.Add(_txtLog);
            panelBottom.Controls.Add(_progressBar);
            panelBottom.Controls.Add(_btnProcess);

            // Master controls layout
            this.Controls.Add(_panelContent);
            this.Controls.Add(_panelTabs);
            this.Controls.Add(_panelHeader);
            this.Controls.Add(panelBottom);
        }

        private void SwitchMode(bool isBatch)
        {
            _isBatchMode = isBatch;
            _panelSingle.Visible = !isBatch;
            _panelBatch.Visible = isBatch;

            if (isBatch)
            {
                _btnTabBatch.BackColor = ColorAccent;
                _btnTabBatch.ForeColor = Color.White;
                _btnTabSingle.BackColor = ColorBg;
                _btnTabSingle.ForeColor = ColorTextMuted;
            }
            else
            {
                _btnTabSingle.BackColor = ColorAccent;
                _btnTabSingle.ForeColor = Color.White;
                _btnTabBatch.BackColor = ColorBg;
                _btnTabBatch.ForeColor = ColorTextMuted;
            }
        }

        private void Log(string message)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<string>(Log), message);
                return;
            }
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            _txtLog.AppendText(string.Format("[{0}] {1}{2}", timestamp, message, Environment.NewLine));
            _txtLog.SelectionStart = _txtLog.TextLength;
            _txtLog.ScrollToCaret();
        }

        private void BrowseSingleFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "PDF Files (*.pdf)|*.pdf";
                ofd.Title = "Select a PDF File";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _selectedSingleFile = ofd.FileName;
                    _lblSelectedFile.Text = _selectedSingleFile;
                    _lblSelectedFile.ForeColor = ColorSuccess;
                    _droppedFilesList.Clear(); // Clear any batch-dropped files
                    Log("Selected single file: " + _selectedSingleFile);
                }
            }
        }

        private void BrowseBatchFolder()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select Folder containing PDF files";
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    _selectedBatchFolder = fbd.SelectedPath;
                    _lblSelectedFolder.Text = _selectedBatchFolder;
                    _lblSelectedFolder.ForeColor = ColorSuccess;
                    _droppedFilesList.Clear(); // Clear any drag-dropped files list
                    
                    // Count PDFs
                    int pdfCount = GetPdfsInFolder(_selectedBatchFolder, _chkSubdirs.Checked).Count;
                    Log(string.Format("Selected folder: {0} (Found {1} PDF files)", _selectedBatchFolder, pdfCount));
                }
            }
        }

        private List<string> GetPdfsInFolder(string folderPath, bool recursive)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
                return new List<string>();

            SearchOption opt = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            return Directory.GetFiles(folderPath, "*.pdf", opt).ToList();
        }

        // --- Drag and Drop Handlers ---
        private void PanelDragDrop_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Any(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase)))
                {
                    e.Effect = DragDropEffects.Copy;
                    _panelDragDrop.BackColor = Color.FromArgb(40, 40, 50);
                    return;
                }
            }
            e.Effect = DragDropEffects.None;
        }

        private void PanelDragDrop_DragDrop(object sender, DragEventArgs e)
        {
            _panelDragDrop.BackColor = ColorCard;
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            var pdfs = files.Where(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase)).ToList();

            if (pdfs.Count == 0)
            {
                MessageBox.Show("No PDF files were dropped.", "Invalid Files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (pdfs.Count == 1)
            {
                // Single PDF dropped
                _selectedSingleFile = pdfs[0];
                _lblSelectedFile.Text = _selectedSingleFile;
                _lblSelectedFile.ForeColor = ColorSuccess;
                _droppedFilesList.Clear();
                SwitchMode(false);
                Log("File selected via Drag & Drop: " + _selectedSingleFile);
            }
            else
            {
                // Multiple PDFs dropped -> Switch to Batch Mode automatically!
                _droppedFilesList = pdfs;
                _selectedBatchFolder = ""; // Clear folder mode path
                _lblSelectedFolder.Text = string.Format("Dropped {0} files directly for processing.", pdfs.Count);
                _lblSelectedFolder.ForeColor = ColorSuccess;
                SwitchMode(true);
                Log(string.Format("Switched to Batch Mode automatically. Dropped {0} files.", pdfs.Count));
                foreach (var f in pdfs)
                {
                    Log(" - " + Path.GetFileName(f));
                }
            }
        }

        // --- Processing Logic ---
        private async Task StartProcessing()
        {
            // Lock UI
            _btnProcess.Enabled = false;
            _btnTabSingle.Enabled = false;
            _btnTabBatch.Enabled = false;
            _progressBar.Value = 0;

            string pagesInput = _isBatchMode ? _txtPagesBatch.Text.Trim() : _txtPagesSingle.Text.Trim();

            try
            {
                if (string.IsNullOrWhiteSpace(pagesInput))
                {
                    throw new ArgumentException("Please enter pages to remove (e.g. 1, 3-5, last).");
                }

                if (_isBatchMode)
                {
                    List<string> targetFiles;
                    if (_droppedFilesList.Count > 0)
                    {
                        targetFiles = new List<string>(_droppedFilesList);
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(_selectedBatchFolder))
                        {
                            throw new ArgumentException("Please select a target folder or drop PDF files.");
                        }
                        targetFiles = GetPdfsInFolder(_selectedBatchFolder, _chkSubdirs.Checked);
                    }

                    if (targetFiles.Count == 0)
                    {
                        throw new ArgumentException("No PDF files found to process.");
                    }

                    Log(string.Format("--- Starting Batch Processing ({0} files) ---", targetFiles.Count));
                    _progressBar.Maximum = targetFiles.Count;

                    int successCount = 0;
                    int failCount = 0;

                    for (int i = 0; i < targetFiles.Count; i++)
                    {
                        string file = targetFiles[i];
                        _progressBar.Value = i;
                        
                        try
                        {
                            await Task.Run(() => 
                            {
                                PdfProcessor.RemovePages(file, pagesInput, (msg) => Log(string.Format("[{0}] {1}", Path.GetFileName(file), msg)));
                            });
                            successCount++;
                        }
                        catch (Exception ex)
                        {
                            Log(string.Format("[Error] Failed to process {0}: {1}", Path.GetFileName(file), ex.Message));
                            failCount++;
                        }
                    }
                    _progressBar.Value = targetFiles.Count;

                    Log("--- Batch Processing Completed ---");
                    Log(string.Format("Results: {0} files processed successfully, {1} failed.", successCount, failCount));
                    MessageBox.Show(string.Format("Batch processing completed.\nSuccessful: {0}\nFailed: {1}", successCount, failCount), 
                        "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Single Mode
                    if (string.IsNullOrEmpty(_selectedSingleFile))
                    {
                        throw new ArgumentException("Please select a PDF file first.");
                    }

                    Log("--- Processing single file: " + Path.GetFileName(_selectedSingleFile) + " ---");
                    _progressBar.Style = ProgressBarStyle.Marquee;

                    string result = await Task.Run(() => 
                    {
                        return PdfProcessor.RemovePages(_selectedSingleFile, pagesInput, (msg) => Log(msg));
                    });

                    _progressBar.Style = ProgressBarStyle.Continuous;
                    _progressBar.Value = 100;
                    Log("--- Processing Completed successfully. ---");
                    
                    MessageBox.Show("PDF file processed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                Log("[Error] " + ex.Message);
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Reset progress bar
                _progressBar.Style = ProgressBarStyle.Continuous;
                if (_progressBar.Value != _progressBar.Maximum)
                {
                    _progressBar.Value = 0;
                }

                // Unlock UI
                _btnProcess.Enabled = true;
                _btnTabSingle.Enabled = true;
                _btnTabBatch.Enabled = true;
            }
        }
    }
}
