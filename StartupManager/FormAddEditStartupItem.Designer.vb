<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class FormAddEditStartupItem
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
        Me.txtProgramName = New System.Windows.Forms.TextBox()
        Me.txtProgramLocation = New System.Windows.Forms.TextBox()
        Me.btnBrowse = New System.Windows.Forms.Button()
        Me.cmbSaveLocation = New System.Windows.Forms.ComboBox()
        Me.btnSaveAutostartItem = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.lblProgramName = New System.Windows.Forms.Label()
        Me.lblProgramLocation = New System.Windows.Forms.Label()
        Me.lblShortcutLocation = New System.Windows.Forms.Label()
        Me.lblTag = New System.Windows.Forms.Label()
        Me.cmbTag = New System.Windows.Forms.ComboBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.lblNotesHint = New System.Windows.Forms.Label()
        Me.OpenFileDialog1 = New System.Windows.Forms.OpenFileDialog()
        Me.SuspendLayout()
        '
        'txtProgramName
        '
        Me.txtProgramName.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtProgramName.Location = New System.Drawing.Point(257, 74)
        Me.txtProgramName.Name = "txtProgramName"
        Me.txtProgramName.Size = New System.Drawing.Size(444, 34)
        Me.txtProgramName.TabIndex = 0
        '
        'txtProgramLocation
        '
        Me.txtProgramLocation.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtProgramLocation.Location = New System.Drawing.Point(257, 160)
        Me.txtProgramLocation.Name = "txtProgramLocation"
        Me.txtProgramLocation.Size = New System.Drawing.Size(598, 34)
        Me.txtProgramLocation.TabIndex = 1
        '
        'btnBrowse
        '
        Me.btnBrowse.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnBrowse.Location = New System.Drawing.Point(885, 160)
        Me.btnBrowse.Name = "btnBrowse"
        Me.btnBrowse.Size = New System.Drawing.Size(123, 52)
        Me.btnBrowse.TabIndex = 2
        Me.btnBrowse.Text = "Browse"
        Me.btnBrowse.UseVisualStyleBackColor = True
        '
        'cmbSaveLocation
        '
        Me.cmbSaveLocation.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbSaveLocation.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbSaveLocation.FormattingEnabled = True
        Me.cmbSaveLocation.Items.AddRange(New Object() {"Current User\Startup Folder", "Current User\Windows Registry\Run", "Current User\Windows Registry\Run Once", "All Users\Startup Folder", "All Users\Windows Registry\Run (32-bit)", "All Users\Windows Registry\Run Once (32-bit)", "All Users\Windows Registry\Run (64-bit)", "All Users\Windows Registry\Run Once (64-bit)"})
        Me.cmbSaveLocation.Location = New System.Drawing.Point(257, 250)
        Me.cmbSaveLocation.Name = "cmbSaveLocation"
        Me.cmbSaveLocation.Size = New System.Drawing.Size(598, 37)
        Me.cmbSaveLocation.TabIndex = 3
        '
        'btnSaveAutostartItem
        '
        Me.btnSaveAutostartItem.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSaveAutostartItem.Location = New System.Drawing.Point(257, 558)
        Me.btnSaveAutostartItem.Name = "btnSaveAutostartItem"
        Me.btnSaveAutostartItem.Size = New System.Drawing.Size(197, 50)
        Me.btnSaveAutostartItem.TabIndex = 6
        Me.btnSaveAutostartItem.Text = "Save"
        Me.btnSaveAutostartItem.UseVisualStyleBackColor = True
        '
        'btnClose
        '
        Me.btnClose.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnClose.Location = New System.Drawing.Point(530, 558)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Size = New System.Drawing.Size(184, 49)
        Me.btnClose.TabIndex = 7
        Me.btnClose.Text = "Close"
        Me.btnClose.UseVisualStyleBackColor = True
        '
        'lblProgramName
        '
        Me.lblProgramName.AutoSize = True
        Me.lblProgramName.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblProgramName.Location = New System.Drawing.Point(28, 74)
        Me.lblProgramName.Name = "lblProgramName"
        Me.lblProgramName.Size = New System.Drawing.Size(178, 29)
        Me.lblProgramName.TabIndex = 6
        Me.lblProgramName.Text = "Name:"
        '
        'lblProgramLocation
        '
        Me.lblProgramLocation.AutoSize = True
        Me.lblProgramLocation.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblProgramLocation.Location = New System.Drawing.Point(28, 163)
        Me.lblProgramLocation.Name = "lblProgramLocation"
        Me.lblProgramLocation.Size = New System.Drawing.Size(202, 29)
        Me.lblProgramLocation.TabIndex = 7
        Me.lblProgramLocation.Text = "Command line:"
        '
        'lblShortcutLocation
        '
        Me.lblShortcutLocation.AutoSize = True
        Me.lblShortcutLocation.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblShortcutLocation.Location = New System.Drawing.Point(28, 250)
        Me.lblShortcutLocation.Name = "lblShortcutLocation"
        Me.lblShortcutLocation.Size = New System.Drawing.Size(197, 29)
        Me.lblShortcutLocation.TabIndex = 10
        Me.lblShortcutLocation.Text = "Location:"
        '
        'lblTag
        '
        Me.lblTag.AutoSize = True
        Me.lblTag.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTag.Location = New System.Drawing.Point(28, 336)
        Me.lblTag.Name = "lblTag"
        Me.lblTag.Size = New System.Drawing.Size(75, 29)
        Me.lblTag.TabIndex = 11
        Me.lblTag.Text = "Tag:"
        '
        'cmbTag
        '
        Me.cmbTag.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbTag.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbTag.FormattingEnabled = True
        Me.cmbTag.Items.AddRange(New Object() {"OK", "Required", "System", "Mine", "Keep Disabled", "Bloat", "Look Up", "For Now", "Fishy", "-"})
        Me.cmbTag.Location = New System.Drawing.Point(257, 336)
        Me.cmbTag.Name = "cmbTag"
        Me.cmbTag.Size = New System.Drawing.Size(300, 37)
        Me.cmbTag.TabIndex = 4
        '
        'lblNotes
        '
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblNotes.Location = New System.Drawing.Point(28, 418)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Size = New System.Drawing.Size(102, 29)
        Me.lblNotes.TabIndex = 12
        Me.lblNotes.Text = "Notes:"
        '
        'txtNotes
        '
        Me.txtNotes.Font = New System.Drawing.Font("Microsoft Sans Serif", 10.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtNotes.Location = New System.Drawing.Point(257, 418)
        Me.txtNotes.MaxLength = 500
        Me.txtNotes.Multiline = True
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
        Me.txtNotes.Size = New System.Drawing.Size(598, 84)
        Me.txtNotes.TabIndex = 5
        '
        'lblNotesHint
        '
        Me.lblNotesHint.AutoSize = True
        Me.lblNotesHint.Font = New System.Drawing.Font("Microsoft Sans Serif", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblNotesHint.ForeColor = System.Drawing.Color.DimGray
        Me.lblNotesHint.Location = New System.Drawing.Point(257, 508)
        Me.lblNotesHint.Name = "lblNotesHint"
        Me.lblNotesHint.Size = New System.Drawing.Size(260, 24)
        Me.lblNotesHint.TabIndex = 13
        Me.lblNotesHint.Text = "Optional (max 500 characters)"
        '
        'OpenFileDialog1
        '
        Me.OpenFileDialog1.FileName = ""
        '
        'FormAddEditStartupItem
        '
        Me.AcceptButton = Me.btnSaveAutostartItem
        Me.AutoScaleDimensions = New System.Drawing.SizeF(11.0!, 24.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.White
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(1074, 650)
        Me.Controls.Add(Me.lblNotesHint)
        Me.Controls.Add(Me.txtNotes)
        Me.Controls.Add(Me.lblNotes)
        Me.Controls.Add(Me.cmbTag)
        Me.Controls.Add(Me.lblTag)
        Me.Controls.Add(Me.lblShortcutLocation)
        Me.Controls.Add(Me.lblProgramLocation)
        Me.Controls.Add(Me.lblProgramName)
        Me.Controls.Add(Me.btnClose)
        Me.Controls.Add(Me.btnSaveAutostartItem)
        Me.Controls.Add(Me.cmbSaveLocation)
        Me.Controls.Add(Me.btnBrowse)
        Me.Controls.Add(Me.txtProgramLocation)
        Me.Controls.Add(Me.txtProgramName)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow
        Me.Name = "FormAddEditStartupItem"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Add / Edit"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents txtProgramName As TextBox
    Friend WithEvents txtProgramLocation As TextBox
    Friend WithEvents btnBrowse As Button
    Friend WithEvents cmbSaveLocation As ComboBox
    Friend WithEvents btnSaveAutostartItem As Button
    Friend WithEvents btnClose As Button
    Friend WithEvents lblProgramName As Label
    Friend WithEvents lblProgramLocation As Label
    Friend WithEvents lblShortcutLocation As Label
    Friend WithEvents lblTag As Label
    Friend WithEvents cmbTag As ComboBox
    Friend WithEvents lblNotes As Label
    Friend WithEvents txtNotes As TextBox
    Friend WithEvents lblNotesHint As Label
    Friend WithEvents OpenFileDialog1 As OpenFileDialog
End Class
