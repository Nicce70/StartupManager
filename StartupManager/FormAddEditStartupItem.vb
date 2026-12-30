Public Class FormAddEditStartupItem
    Private Sub btnBrowse_Click(sender As Object, e As EventArgs) Handles btnBrowse.Click
        ' Skapa en OpenFileDialog och sätt filer för att kunna välja program
        OpenFileDialog1.Title = "Välj Program"
        OpenFileDialog1.Filter = "Exe Files (*.exe)|*.exe|All Files (*.*)|*.*"

        ' Om användaren väljer en fil, sätt den i textfältet txtProgramLocation
        If OpenFileDialog1.ShowDialog() = DialogResult.OK Then
            txtProgramLocation.Text = OpenFileDialog1.FileName
        End If
    End Sub


    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        ' Stänger formuläret när Close-knappen klickas
        Me.Close()
    End Sub

    Private Sub btnSaveAutostartItem_Click(sender As Object, e As EventArgs) Handles btnSaveAutostartItem.Click
        ' Hämta och rensa bort inledande/avslutande mellanslag från textfälten
        Dim programName As String = txtProgramName.Text.Trim()
        Dim programLocation As String = txtProgramLocation.Text.Trim()

        ' Kontrollera att användaren har fyllt i programnamn
        If String.IsNullOrWhiteSpace(programName) Then
            MessageBox.Show("Please enter a program name.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtProgramName.Focus()
            Return
        End If

        ' Kontrollera att användaren har valt eller angett en filsökväg
        If String.IsNullOrWhiteSpace(programLocation) Then
            MessageBox.Show("Please enter or browse for a program location.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtProgramLocation.Focus()
            Return
        End If

        ' Kontrollera att ett värde är valt i ComboBoxen så att programmet inte kraschar
        If cmbSaveLocation.SelectedItem Is Nothing Then
            MessageBox.Show("Please select a save location.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            cmbSaveLocation.Focus()
            Return
        End If

        ' Spara tillbaka rensade värden och returnera OK så att Form1 utför själva sparandet och uppdaterar listan
        txtProgramName.Text = programName
        txtProgramLocation.Text = programLocation
        txtNotes.Text = txtNotes.Text.Trim()
        Me.DialogResult = DialogResult.OK

        ' Stäng formuläret efter att ha validerat
        Me.Close()

    End Sub

    Private Sub FormAddEditStartupItem_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Fyll ComboBox med de 8 platserna
        'cmbSaveLocation.Items.Add("Current User\Startup Folder")
        'cmbSaveLocation.Items.Add("Current User\Windows Registry\Run")
        'cmbSaveLocation.Items.Add("Current User\Windows Registry\Run Once")
        'cmbSaveLocation.Items.Add("All Users\Startup Folder")
        'cmbSaveLocation.Items.Add("All Users\Windows Registry\Run (32-bit)")
        'cmbSaveLocation.Items.Add("All Users\Windows Registry\Run Once (32-bit)")
        'cmbSaveLocation.Items.Add("All Users\Windows Registry\Run (64-bit)")
        'cmbSaveLocation.Items.Add("All Users\Windows Registry\Run Once (64-bit)")

        ' Valfritt: välj ett standardvärde (t.ex. första objektet)
        'cmbSaveLocation.SelectedIndex = 0

        ' Förvälj "-" i Tag-listan om ingen tagg redan har satts av Form1
        If cmbTag.SelectedIndex = -1 Then
            Dim defaultTagIdx As Integer = cmbTag.Items.IndexOf("-")
            If defaultTagIdx >= 0 Then cmbTag.SelectedIndex = defaultTagIdx
        End If
    End Sub

End Class