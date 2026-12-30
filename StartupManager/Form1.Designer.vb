<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Form1
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(Form1))
        Me.lvwStartupItems = New System.Windows.Forms.ListView()
        Me.CheckBoxEnabled = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ID = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.Program = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ShortcutLocation = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colPath = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.PhysicalLocation = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colCompany = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colDescription = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colFileVersion = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colModified = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colDigitalSignature = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colStatus = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.colNotes = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.contextMenuListView = New System.Windows.Forms.ContextMenuStrip(Me.components)
        Me.EditToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.EnableDisableToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.DeleteToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.LaunchToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.ToolStripSeparator5 = New System.Windows.Forms.ToolStripSeparator()
        Me.SetStatusToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.EditNoteToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.ToolStripSeparator4 = New System.Windows.Forms.ToolStripSeparator()
        Me.CopyTextToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.CopyPathToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.BackupToRegToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.ToolStripSeparator1 = New System.Windows.Forms.ToolStripSeparator()
        Me.OpenSourceToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.OpenFilesFolderToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.ToolStripSeparator2 = New System.Windows.Forms.ToolStripSeparator()
        Me.RefreshListToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.ToolStripSeparator3 = New System.Windows.Forms.ToolStripSeparator()
        Me.SearchOnlineToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.CheckVirusTotalToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.FilePropertiesToolStripMenuItem = New System.Windows.Forms.ToolStripMenuItem()
        Me.imageListIcons = New System.Windows.Forms.ImageList(Me.components)
        Me.btnAdd = New System.Windows.Forms.Button()
        Me.btnDelete = New System.Windows.Forms.Button()
        Me.btnEdit = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.pnlStatusFilter = New System.Windows.Forms.FlowLayoutPanel()
        Me.rdoShowAll = New System.Windows.Forms.RadioButton()
        Me.rdoShowEnabled = New System.Windows.Forms.RadioButton()
        Me.rdoShowDisabled = New System.Windows.Forms.RadioButton()
        Me.pnlFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.chkColorByLocation = New System.Windows.Forms.CheckBox()
        Me.chkShowWindowsTasks = New System.Windows.Forms.CheckBox()
        Me.chkHideMicrosoftEntries = New System.Windows.Forms.CheckBox()
        Me.btnServices = New System.Windows.Forms.Button()
        Me.btnProcesses = New System.Windows.Forms.Button()
        Me.btnExport = New System.Windows.Forms.Button()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.btnClearSearch = New System.Windows.Forms.Button()
        Me.statusStripMain = New System.Windows.Forms.StatusStrip()
        Me.lblStatusCount = New System.Windows.Forms.ToolStripStatusLabel()
        Me.lblStatusNew = New System.Windows.Forms.ToolStripStatusLabel()
        Me.lblStatusMissing = New System.Windows.Forms.ToolStripStatusLabel()
        Me.lblStatusHint = New System.Windows.Forms.ToolStripStatusLabel()
        Me.lblStatusUserRole = New System.Windows.Forms.ToolStripStatusLabel()
        Me.lblStatusHelp = New System.Windows.Forms.ToolStripStatusLabel()
        Me.toolTipMain = New System.Windows.Forms.ToolTip(Me.components)
        Me.contextMenuListView.SuspendLayout()
        Me.pnlStatusFilter.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.statusStripMain.SuspendLayout()
        Me.SuspendLayout()
        '
        'lvwStartupItems
        '
        Me.lvwStartupItems.Activation = System.Windows.Forms.ItemActivation.OneClick
        Me.lvwStartupItems.AllowColumnReorder = True
        Me.lvwStartupItems.AllowDrop = True
        Me.lvwStartupItems.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lvwStartupItems.CheckBoxes = True
        Me.lvwStartupItems.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.CheckBoxEnabled, Me.ID, Me.Program, Me.ShortcutLocation, Me.colPath, Me.PhysicalLocation, Me.colCompany, Me.colDescription, Me.colFileVersion, Me.colModified, Me.colDigitalSignature, Me.colStatus, Me.colNotes})
        Me.lvwStartupItems.ContextMenuStrip = Me.contextMenuListView
        Me.lvwStartupItems.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lvwStartupItems.FullRowSelect = True
        Me.lvwStartupItems.HideSelection = False
        Me.lvwStartupItems.Location = New System.Drawing.Point(12, 133)
        Me.lvwStartupItems.MultiSelect = False
        Me.lvwStartupItems.Name = "lvwStartupItems"
        Me.lvwStartupItems.OwnerDraw = True
        Me.lvwStartupItems.Size = New System.Drawing.Size(1912, 685)
        Me.lvwStartupItems.TabIndex = 6
        Me.lvwStartupItems.UseCompatibleStateImageBehavior = False
        Me.lvwStartupItems.View = System.Windows.Forms.View.Details
        '
        'CheckBoxEnabled
        '
        Me.CheckBoxEnabled.Text = "Enabled"
        Me.CheckBoxEnabled.Width = 120
        '
        'ID
        '
        Me.ID.Text = "#"
        '
        'Program
        '
        Me.Program.Text = "Name"
        Me.Program.Width = 280
        '
        'ShortcutLocation
        '
        Me.ShortcutLocation.Text = "Location"
        Me.ShortcutLocation.Width = 400
        '
        'colPath
        '
        Me.colPath.Text = "Command Line"
        Me.colPath.Width = 400
        '
        'PhysicalLocation
        '
        Me.PhysicalLocation.Text = "Source"
        Me.PhysicalLocation.Width = 600
        '
        'colCompany
        '
        Me.colCompany.Text = "Publisher"
        Me.colCompany.Width = 180
        '
        'colDescription
        '
        Me.colDescription.Text = "Description"
        Me.colDescription.Width = 0
        '
        'colFileVersion
        '
        Me.colFileVersion.Text = "File Version"
        Me.colFileVersion.Width = 0
        '
        'colModified
        '
        Me.colModified.Text = "Modified"
        Me.colModified.Width = 0
        '
        'colDigitalSignature
        '
        Me.colDigitalSignature.Text = "Digital Signature"
        Me.colDigitalSignature.Width = 0
        '
        'colStatus
        '
        Me.colStatus.Text = "Tag"
        Me.colStatus.Width = 105
        '
        'colNotes
        '
        Me.colNotes.Text = "Notes"
        Me.colNotes.Width = 0
        '
        'contextMenuListView
        '
        Me.contextMenuListView.ImageScalingSize = New System.Drawing.Size(28, 28)
        Me.contextMenuListView.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.EditToolStripMenuItem, Me.EnableDisableToolStripMenuItem, Me.DeleteToolStripMenuItem, Me.LaunchToolStripMenuItem, Me.ToolStripSeparator5, Me.SetStatusToolStripMenuItem, Me.EditNoteToolStripMenuItem, Me.ToolStripSeparator4, Me.CopyTextToolStripMenuItem, Me.CopyPathToolStripMenuItem, Me.BackupToRegToolStripMenuItem, Me.ToolStripSeparator1, Me.OpenSourceToolStripMenuItem, Me.OpenFilesFolderToolStripMenuItem, Me.ToolStripSeparator2, Me.RefreshListToolStripMenuItem, Me.ToolStripSeparator3, Me.SearchOnlineToolStripMenuItem, Me.CheckVirusTotalToolStripMenuItem, Me.FilePropertiesToolStripMenuItem})
        Me.contextMenuListView.Name = "ContextMenuStrip1"
        Me.contextMenuListView.Size = New System.Drawing.Size(307, 574)
        '
        'EditToolStripMenuItem
        '
        Me.EditToolStripMenuItem.Name = "EditToolStripMenuItem"
        Me.EditToolStripMenuItem.ShortcutKeyDisplayString = "F2"
        Me.EditToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.EditToolStripMenuItem.Text = "Edit"
        '
        'EnableDisableToolStripMenuItem
        '
        Me.EnableDisableToolStripMenuItem.Name = "EnableDisableToolStripMenuItem"
        Me.EnableDisableToolStripMenuItem.ShortcutKeyDisplayString = "Space"
        Me.EnableDisableToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.EnableDisableToolStripMenuItem.Text = "Enable/Disable"
        '
        'DeleteToolStripMenuItem
        '
        Me.DeleteToolStripMenuItem.Name = "DeleteToolStripMenuItem"
        Me.DeleteToolStripMenuItem.ShortcutKeyDisplayString = "Del"
        Me.DeleteToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.DeleteToolStripMenuItem.Text = "Delete"
        '
        'LaunchToolStripMenuItem
        '
        Me.LaunchToolStripMenuItem.Name = "LaunchToolStripMenuItem"
        Me.LaunchToolStripMenuItem.ShortcutKeyDisplayString = "Ctrl+R"
        Me.LaunchToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.LaunchToolStripMenuItem.Text = "Run"
        '
        'ToolStripSeparator5
        '
        Me.ToolStripSeparator5.Name = "ToolStripSeparator5"
        Me.ToolStripSeparator5.Size = New System.Drawing.Size(303, 6)
        '
        'SetStatusToolStripMenuItem
        '
        Me.SetStatusToolStripMenuItem.Name = "SetStatusToolStripMenuItem"
        Me.SetStatusToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.SetStatusToolStripMenuItem.Text = "Set tag"
        '
        'EditNoteToolStripMenuItem
        '
        Me.EditNoteToolStripMenuItem.Name = "EditNoteToolStripMenuItem"
        Me.EditNoteToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.EditNoteToolStripMenuItem.Text = "Edit note..."
        '
        'ToolStripSeparator4
        '
        Me.ToolStripSeparator4.Name = "ToolStripSeparator4"
        Me.ToolStripSeparator4.Size = New System.Drawing.Size(303, 6)
        '
        'CopyTextToolStripMenuItem
        '
        Me.CopyTextToolStripMenuItem.Name = "CopyTextToolStripMenuItem"
        Me.CopyTextToolStripMenuItem.ShortcutKeyDisplayString = "Ctrl+C"
        Me.CopyTextToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.CopyTextToolStripMenuItem.Text = "Copy as text"
        '
        'CopyPathToolStripMenuItem
        '
        Me.CopyPathToolStripMenuItem.Name = "CopyPathToolStripMenuItem"
        Me.CopyPathToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.CopyPathToolStripMenuItem.Text = "Copy command line"
        '
        'BackupToRegToolStripMenuItem
        '
        Me.BackupToRegToolStripMenuItem.Name = "BackupToRegToolStripMenuItem"
        Me.BackupToRegToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.BackupToRegToolStripMenuItem.Text = "Backup to .reg..."
        '
        'ToolStripSeparator1
        '
        Me.ToolStripSeparator1.Name = "ToolStripSeparator1"
        Me.ToolStripSeparator1.Size = New System.Drawing.Size(303, 6)
        '
        'OpenSourceToolStripMenuItem
        '
        Me.OpenSourceToolStripMenuItem.Name = "OpenSourceToolStripMenuItem"
        Me.OpenSourceToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.OpenSourceToolStripMenuItem.Text = "Open in Registry Editor"
        '
        'OpenFilesFolderToolStripMenuItem
        '
        Me.OpenFilesFolderToolStripMenuItem.Name = "OpenFilesFolderToolStripMenuItem"
        Me.OpenFilesFolderToolStripMenuItem.ShortcutKeyDisplayString = "Ctrl+O"
        Me.OpenFilesFolderToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.OpenFilesFolderToolStripMenuItem.Text = "Open file folder"
        '
        'ToolStripSeparator2
        '
        Me.ToolStripSeparator2.Name = "ToolStripSeparator2"
        Me.ToolStripSeparator2.Size = New System.Drawing.Size(303, 6)
        '
        'RefreshListToolStripMenuItem
        '
        Me.RefreshListToolStripMenuItem.Name = "RefreshListToolStripMenuItem"
        Me.RefreshListToolStripMenuItem.ShortcutKeyDisplayString = "F5"
        Me.RefreshListToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.RefreshListToolStripMenuItem.Text = "Refresh list"
        '
        'ToolStripSeparator3
        '
        Me.ToolStripSeparator3.Name = "ToolStripSeparator3"
        Me.ToolStripSeparator3.Size = New System.Drawing.Size(303, 6)
        '
        'SearchOnlineToolStripMenuItem
        '
        Me.SearchOnlineToolStripMenuItem.Name = "SearchOnlineToolStripMenuItem"
        Me.SearchOnlineToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.SearchOnlineToolStripMenuItem.Text = "Search online"
        '
        'CheckVirusTotalToolStripMenuItem
        '
        Me.CheckVirusTotalToolStripMenuItem.Name = "CheckVirusTotalToolStripMenuItem"
        Me.CheckVirusTotalToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.CheckVirusTotalToolStripMenuItem.Text = "Check on VirusTotal"
        '
        'FilePropertiesToolStripMenuItem
        '
        Me.FilePropertiesToolStripMenuItem.Name = "FilePropertiesToolStripMenuItem"
        Me.FilePropertiesToolStripMenuItem.ShortcutKeyDisplayString = "Ctrl+I"
        Me.FilePropertiesToolStripMenuItem.Size = New System.Drawing.Size(306, 36)
        Me.FilePropertiesToolStripMenuItem.Text = "File properties"
        '
        'imageListIcons
        '
        Me.imageListIcons.ColorDepth = System.Windows.Forms.ColorDepth.Depth32Bit
        Me.imageListIcons.ImageSize = New System.Drawing.Size(32, 32)
        Me.imageListIcons.TransparentColor = System.Drawing.Color.Transparent
        '
        'btnAdd
        '
        Me.btnAdd.BackColor = System.Drawing.Color.RoyalBlue
        Me.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnAdd.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnAdd.ForeColor = System.Drawing.Color.White
        Me.btnAdd.Image = Global.StartupManager.My.Resources.Resources.ikonAdd
        Me.btnAdd.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnAdd.Location = New System.Drawing.Point(12, 21)
        Me.btnAdd.Name = "btnAdd"
        Me.btnAdd.Padding = New System.Windows.Forms.Padding(18, 0, 0, 0)
        Me.btnAdd.Size = New System.Drawing.Size(214, 96)
        Me.btnAdd.TabIndex = 1
        Me.btnAdd.Text = "Add"
        Me.btnAdd.UseVisualStyleBackColor = False
        '
        'btnDelete
        '
        Me.btnDelete.BackColor = System.Drawing.Color.RoyalBlue
        Me.btnDelete.Enabled = False
        Me.btnDelete.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnDelete.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnDelete.ForeColor = System.Drawing.Color.White
        Me.btnDelete.Image = Global.StartupManager.My.Resources.Resources.ikonDelete
        Me.btnDelete.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnDelete.Location = New System.Drawing.Point(476, 21)
        Me.btnDelete.Name = "btnDelete"
        Me.btnDelete.Padding = New System.Windows.Forms.Padding(18, 0, 0, 0)
        Me.btnDelete.Size = New System.Drawing.Size(214, 96)
        Me.btnDelete.TabIndex = 3
        Me.btnDelete.Text = "Delete"
        Me.btnDelete.UseVisualStyleBackColor = False
        '
        'btnEdit
        '
        Me.btnEdit.BackColor = System.Drawing.Color.RoyalBlue
        Me.btnEdit.Enabled = False
        Me.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnEdit.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnEdit.ForeColor = System.Drawing.Color.White
        Me.btnEdit.Image = Global.StartupManager.My.Resources.Resources.ikonEdit
        Me.btnEdit.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnEdit.Location = New System.Drawing.Point(244, 21)
        Me.btnEdit.Name = "btnEdit"
        Me.btnEdit.Padding = New System.Windows.Forms.Padding(18, 0, 0, 0)
        Me.btnEdit.Size = New System.Drawing.Size(214, 96)
        Me.btnEdit.TabIndex = 2
        Me.btnEdit.Text = "Edit"
        Me.btnEdit.UseVisualStyleBackColor = False
        '
        'btnRefresh
        '
        Me.btnRefresh.BackColor = System.Drawing.Color.RoyalBlue
        Me.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnRefresh.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnRefresh.ForeColor = System.Drawing.Color.White
        Me.btnRefresh.Image = Global.StartupManager.My.Resources.Resources.ikonRefresh
        Me.btnRefresh.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnRefresh.Location = New System.Drawing.Point(750, 21)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Padding = New System.Windows.Forms.Padding(18, 0, 0, 0)
        Me.btnRefresh.Size = New System.Drawing.Size(214, 96)
        Me.btnRefresh.TabIndex = 4
        Me.btnRefresh.Text = "    Refresh"
        Me.btnRefresh.UseVisualStyleBackColor = False
        '
        'pnlStatusFilter
        '
        Me.pnlStatusFilter.Controls.Add(Me.rdoShowAll)
        Me.pnlStatusFilter.Controls.Add(Me.rdoShowEnabled)
        Me.pnlStatusFilter.Controls.Add(Me.rdoShowDisabled)
        Me.pnlStatusFilter.FlowDirection = System.Windows.Forms.FlowDirection.TopDown
        Me.pnlStatusFilter.Location = New System.Drawing.Point(994, 16)
        Me.pnlStatusFilter.Name = "pnlStatusFilter"
        Me.pnlStatusFilter.Size = New System.Drawing.Size(138, 108)
        Me.pnlStatusFilter.TabIndex = 5
        Me.pnlStatusFilter.WrapContents = False
        '
        'rdoShowAll
        '
        Me.rdoShowAll.AutoSize = True
        Me.rdoShowAll.Checked = True
        Me.rdoShowAll.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.rdoShowAll.Location = New System.Drawing.Point(3, 1)
        Me.rdoShowAll.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.rdoShowAll.Name = "rdoShowAll"
        Me.rdoShowAll.Size = New System.Drawing.Size(132, 33)
        Me.rdoShowAll.TabIndex = 0
        Me.rdoShowAll.TabStop = True
        Me.rdoShowAll.Text = "Show All"
        Me.rdoShowAll.UseVisualStyleBackColor = True
        '
        'rdoShowEnabled
        '
        Me.rdoShowEnabled.AutoSize = True
        Me.rdoShowEnabled.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.rdoShowEnabled.Location = New System.Drawing.Point(3, 36)
        Me.rdoShowEnabled.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.rdoShowEnabled.Name = "rdoShowEnabled"
        Me.rdoShowEnabled.Size = New System.Drawing.Size(128, 33)
        Me.rdoShowEnabled.TabIndex = 1
        Me.rdoShowEnabled.Text = "Enabled"
        Me.rdoShowEnabled.UseVisualStyleBackColor = True
        '
        'rdoShowDisabled
        '
        Me.rdoShowDisabled.AutoSize = True
        Me.rdoShowDisabled.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.rdoShowDisabled.Location = New System.Drawing.Point(3, 71)
        Me.rdoShowDisabled.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.rdoShowDisabled.Name = "rdoShowDisabled"
        Me.rdoShowDisabled.Size = New System.Drawing.Size(134, 33)
        Me.rdoShowDisabled.TabIndex = 2
        Me.rdoShowDisabled.Text = "Disabled"
        Me.rdoShowDisabled.UseVisualStyleBackColor = True
        '
        'pnlFilters
        '
        Me.pnlFilters.Controls.Add(Me.chkColorByLocation)
        Me.pnlFilters.Controls.Add(Me.chkShowWindowsTasks)
        Me.pnlFilters.Controls.Add(Me.chkHideMicrosoftEntries)
        Me.pnlFilters.FlowDirection = System.Windows.Forms.FlowDirection.TopDown
        Me.pnlFilters.Location = New System.Drawing.Point(1164, 16)
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Size = New System.Drawing.Size(275, 108)
        Me.pnlFilters.TabIndex = 6
        Me.pnlFilters.WrapContents = False
        '
        'chkColorByLocation
        '
        Me.chkColorByLocation.AutoSize = True
        Me.chkColorByLocation.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.chkColorByLocation.Location = New System.Drawing.Point(3, 1)
        Me.chkColorByLocation.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.chkColorByLocation.Name = "chkColorByLocation"
        Me.chkColorByLocation.Size = New System.Drawing.Size(219, 33)
        Me.chkColorByLocation.TabIndex = 0
        Me.chkColorByLocation.Text = "Color by location"
        Me.chkColorByLocation.UseVisualStyleBackColor = True
        '
        'chkShowWindowsTasks
        '
        Me.chkShowWindowsTasks.AutoSize = True
        Me.chkShowWindowsTasks.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.chkShowWindowsTasks.Location = New System.Drawing.Point(3, 36)
        Me.chkShowWindowsTasks.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.chkShowWindowsTasks.Name = "chkShowWindowsTasks"
        Me.chkShowWindowsTasks.Size = New System.Drawing.Size(279, 33)
        Me.chkShowWindowsTasks.TabIndex = 1
        Me.chkShowWindowsTasks.Text = "Show scheduled tasks"
        Me.chkShowWindowsTasks.UseVisualStyleBackColor = True
        '
        'chkHideMicrosoftEntries
        '
        Me.chkHideMicrosoftEntries.AutoSize = True
        Me.chkHideMicrosoftEntries.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.chkHideMicrosoftEntries.Location = New System.Drawing.Point(3, 71)
        Me.chkHideMicrosoftEntries.Margin = New System.Windows.Forms.Padding(3, 1, 3, 1)
        Me.chkHideMicrosoftEntries.Name = "chkHideMicrosoftEntries"
        Me.chkHideMicrosoftEntries.Size = New System.Drawing.Size(273, 33)
        Me.chkHideMicrosoftEntries.TabIndex = 2
        Me.chkHideMicrosoftEntries.Text = "Hide Microsoft entries"
        Me.chkHideMicrosoftEntries.UseVisualStyleBackColor = True
        '
        'btnServices
        '
        Me.btnServices.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnServices.Location = New System.Drawing.Point(1470, 21)
        Me.btnServices.Name = "btnServices"
        Me.btnServices.Size = New System.Drawing.Size(214, 44)
        Me.btnServices.TabIndex = 7
        Me.btnServices.Text = "Services"
        Me.btnServices.UseVisualStyleBackColor = True
        '
        'btnProcesses
        '
        Me.btnProcesses.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnProcesses.Location = New System.Drawing.Point(1470, 73)
        Me.btnProcesses.Name = "btnProcesses"
        Me.btnProcesses.Size = New System.Drawing.Size(214, 44)
        Me.btnProcesses.TabIndex = 8
        Me.btnProcesses.Text = "Processes"
        Me.btnProcesses.UseVisualStyleBackColor = True
        '
        'btnExport
        '
        Me.btnExport.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnExport.Location = New System.Drawing.Point(1702, 21)
        Me.btnExport.Name = "btnExport"
        Me.btnExport.Size = New System.Drawing.Size(214, 44)
        Me.btnExport.TabIndex = 9
        Me.btnExport.Text = "Export"
        Me.btnExport.UseVisualStyleBackColor = True
        '
        'txtSearch
        '
        Me.txtSearch.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtSearch.Location = New System.Drawing.Point(1702, 78)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.Size = New System.Drawing.Size(176, 34)
        Me.txtSearch.TabIndex = 10
        '
        'btnClearSearch
        '
        Me.btnClearSearch.Enabled = False
        Me.btnClearSearch.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnClearSearch.Location = New System.Drawing.Point(1882, 77)
        Me.btnClearSearch.Name = "btnClearSearch"
        Me.btnClearSearch.Size = New System.Drawing.Size(34, 36)
        Me.btnClearSearch.TabIndex = 11
        Me.btnClearSearch.TabStop = False
        Me.btnClearSearch.Text = "×"
        Me.btnClearSearch.UseVisualStyleBackColor = True
        '
        'statusStripMain
        '
        Me.statusStripMain.Font = New System.Drawing.Font("Microsoft Sans Serif", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.statusStripMain.ImageScalingSize = New System.Drawing.Size(28, 28)
        Me.statusStripMain.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.lblStatusCount, Me.lblStatusNew, Me.lblStatusMissing, Me.lblStatusHint, Me.lblStatusUserRole, Me.lblStatusHelp})
        Me.statusStripMain.Location = New System.Drawing.Point(0, 822)
        Me.statusStripMain.Name = "statusStripMain"
        Me.statusStripMain.ShowItemToolTips = True
        Me.statusStripMain.Size = New System.Drawing.Size(1936, 38)
        Me.statusStripMain.TabIndex = 8
        Me.statusStripMain.Text = "statusStripMain"
        '
        'lblStatusCount
        '
        Me.lblStatusCount.Name = "lblStatusCount"
        Me.lblStatusCount.Size = New System.Drawing.Size(1579, 29)
        Me.lblStatusCount.Spring = True
        Me.lblStatusCount.Text = "0 items (0 enabled, 0 disabled)"
        Me.lblStatusCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'lblStatusNew
        '
        Me.lblStatusNew.ActiveLinkColor = System.Drawing.Color.FromArgb(CType(CType(120, Byte), Integer), CType(CType(80, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.lblStatusNew.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.lblStatusNew.IsLink = True
        Me.lblStatusNew.LinkBehavior = System.Windows.Forms.LinkBehavior.NeverUnderline
        Me.lblStatusNew.LinkColor = System.Drawing.Color.FromArgb(CType(CType(154, Byte), Integer), CType(CType(107, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.lblStatusNew.Name = "lblStatusNew"
        Me.lblStatusNew.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.lblStatusNew.Size = New System.Drawing.Size(20, 29)
        Me.lblStatusNew.ToolTipText = "Click to filter only new items (click again to clear)"
        Me.lblStatusNew.Visible = False
        '
        'lblStatusMissing
        '
        Me.lblStatusMissing.ActiveLinkColor = System.Drawing.Color.DarkRed
        Me.lblStatusMissing.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.lblStatusMissing.IsLink = True
        Me.lblStatusMissing.LinkBehavior = System.Windows.Forms.LinkBehavior.NeverUnderline
        Me.lblStatusMissing.LinkColor = System.Drawing.Color.Firebrick
        Me.lblStatusMissing.Name = "lblStatusMissing"
        Me.lblStatusMissing.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.lblStatusMissing.Size = New System.Drawing.Size(20, 29)
        Me.lblStatusMissing.ToolTipText = "Click to filter only items with missing files (click again to clear)"
        Me.lblStatusMissing.Visible = False
        '
        'lblStatusHint
        '
        Me.lblStatusHint.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.lblStatusHint.ForeColor = System.Drawing.SystemColors.GrayText
        Me.lblStatusHint.Name = "lblStatusHint"
        Me.lblStatusHint.Padding = New System.Windows.Forms.Padding(8, 0, 8, 0)
        Me.lblStatusHint.Size = New System.Drawing.Size(20, 29)
        Me.lblStatusHint.Visible = False
        '
        'lblStatusUserRole
        '
        Me.lblStatusUserRole.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.lblStatusUserRole.LinkBehavior = System.Windows.Forms.LinkBehavior.NeverUnderline
        Me.lblStatusUserRole.Name = "lblStatusUserRole"
        Me.lblStatusUserRole.Padding = New System.Windows.Forms.Padding(8, 0, 4, 0)
        Me.lblStatusUserRole.Size = New System.Drawing.Size(163, 29)
        Me.lblStatusUserRole.Text = "Standard user"
        '
        'lblStatusHelp
        '
        Me.lblStatusHelp.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.lblStatusHelp.IsLink = True
        Me.lblStatusHelp.LinkBehavior = System.Windows.Forms.LinkBehavior.NeverUnderline
        Me.lblStatusHelp.Name = "lblStatusHelp"
        Me.lblStatusHelp.Padding = New System.Windows.Forms.Padding(8, 0, 6, 0)
        Me.lblStatusHelp.Size = New System.Drawing.Size(119, 29)
        Me.lblStatusHelp.Text = "Help (F1)"
        Me.lblStatusHelp.ToolTipText = "Show keyboard shortcuts and information (F1)"
        '
        'Form1
        '
        Me.AllowDrop = True
        Me.AutoScaleDimensions = New System.Drawing.SizeF(11.0!, 24.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1936, 860)
        Me.Controls.Add(Me.btnClearSearch)
        Me.Controls.Add(Me.txtSearch)
        Me.Controls.Add(Me.btnExport)
        Me.Controls.Add(Me.btnProcesses)
        Me.Controls.Add(Me.btnServices)
        Me.Controls.Add(Me.pnlStatusFilter)
        Me.Controls.Add(Me.pnlFilters)
        Me.Controls.Add(Me.btnAdd)
        Me.Controls.Add(Me.btnDelete)
        Me.Controls.Add(Me.btnEdit)
        Me.Controls.Add(Me.lvwStartupItems)
        Me.Controls.Add(Me.btnRefresh)
        Me.Controls.Add(Me.statusStripMain)
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.KeyPreview = True
        Me.Name = "Form1"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Startup Manager 1.6.5"
        Me.contextMenuListView.ResumeLayout(False)
        Me.pnlStatusFilter.ResumeLayout(False)
        Me.pnlStatusFilter.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.pnlFilters.PerformLayout()
        Me.statusStripMain.ResumeLayout(False)
        Me.statusStripMain.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents btnRefresh As Button
    Friend WithEvents pnlStatusFilter As FlowLayoutPanel
    Friend WithEvents rdoShowAll As RadioButton
    Friend WithEvents rdoShowEnabled As RadioButton
    Friend WithEvents rdoShowDisabled As RadioButton
    Friend WithEvents pnlFilters As FlowLayoutPanel
    Friend WithEvents chkColorByLocation As CheckBox
    Friend WithEvents chkShowWindowsTasks As CheckBox
    Friend WithEvents chkHideMicrosoftEntries As CheckBox
    Friend WithEvents btnServices As Button
    Friend WithEvents btnProcesses As Button
    Friend WithEvents btnExport As Button
    Friend WithEvents txtSearch As TextBox
    Friend WithEvents btnClearSearch As Button
    Friend WithEvents statusStripMain As StatusStrip
    Friend WithEvents lblStatusCount As ToolStripStatusLabel
    Friend WithEvents lblStatusNew As ToolStripStatusLabel
    Friend WithEvents lblStatusMissing As ToolStripStatusLabel
    Friend WithEvents lblStatusHint As ToolStripStatusLabel
    Friend WithEvents lblStatusHelp As ToolStripStatusLabel
    Friend WithEvents lblStatusUserRole As ToolStripStatusLabel
    Friend WithEvents toolTipMain As ToolTip
    Friend WithEvents lvwStartupItems As ListView
    Friend WithEvents CheckBoxEnabled As ColumnHeader
    Friend WithEvents Program As ColumnHeader
    Friend WithEvents colCompany As ColumnHeader
    Friend WithEvents colDescription As ColumnHeader
    Friend WithEvents colFileVersion As ColumnHeader
    Friend WithEvents colModified As ColumnHeader
    Friend WithEvents colDigitalSignature As ColumnHeader
    Friend WithEvents colStatus As ColumnHeader
    Friend WithEvents colNotes As ColumnHeader
    Friend WithEvents ShortcutLocation As ColumnHeader
    Friend WithEvents colPath As ColumnHeader
    Friend WithEvents btnEdit As Button
    Friend WithEvents btnDelete As Button
    Friend WithEvents btnAdd As Button
    Friend WithEvents imageListIcons As ImageList
    Friend WithEvents PhysicalLocation As ColumnHeader
    Friend WithEvents ID As ColumnHeader
    Friend WithEvents contextMenuListView As ContextMenuStrip
    Friend WithEvents EditToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents EnableDisableToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents DeleteToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents LaunchToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents ToolStripSeparator5 As ToolStripSeparator
    Friend WithEvents SetStatusToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents EditNoteToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents ToolStripSeparator4 As ToolStripSeparator
    Friend WithEvents CopyTextToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents ToolStripSeparator1 As ToolStripSeparator
    Friend WithEvents CopyPathToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents BackupToRegToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents OpenSourceToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents OpenFilesFolderToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents ToolStripSeparator2 As ToolStripSeparator
    Friend WithEvents RefreshListToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents ToolStripSeparator3 As ToolStripSeparator
    Friend WithEvents SearchOnlineToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents CheckVirusTotalToolStripMenuItem As ToolStripMenuItem
    Friend WithEvents FilePropertiesToolStripMenuItem As ToolStripMenuItem
End Class
