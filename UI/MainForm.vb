Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Windows.Forms
Imports PdfFontEmbedTenkenKoubou.Core
Namespace UI
    Public Class MainForm
        Inherits Form
        Private ReadOnly _txtFolder As New TextBox()
        Private ReadOnly _btnBrowse As New Button()
        Private ReadOnly _btnRun As New Button()
        Private ReadOnly _btnTxt As New Button()
        Private ReadOnly _btnCsv As New Button()
        Private ReadOnly _list As New ListView()
        Private ReadOnly _txtReport As New TextBox()
        Private _reports As List(Of PdfFontReport) = Nothing
        Public Sub New()
            Text = "PDFフォント埋め込み点検工房 (無料版)"
            Width = 980 : Height = 640
            StartPosition = FormStartPosition.CenterScreen
            _txtFolder.SetBounds(12, 12, 700, 23)
            _btnBrowse.Text = "フォルダ参照..." : _btnBrowse.SetBounds(720, 11, 110, 25)
            _btnRun.Text = "点検する" : _btnRun.SetBounds(838, 11, 110, 25)
            AddHandler _btnBrowse.Click, AddressOf OnBrowse
            AddHandler _btnRun.Click, AddressOf OnRun
            _list.SetBounds(12, 48, 936, 260)
            _list.View = View.Details : _list.FullRowSelect = True : _list.GridLines = True
            _list.Columns.Add("ファイル名", 200) : _list.Columns.Add("フォント名", 200)
            _list.Columns.Add("Subtype", 90) : _list.Columns.Add("判定", 150) : _list.Columns.Add("使用ページ", 200)
            _btnTxt.Text = "レポート (TXT) を保存" : _btnTxt.SetBounds(12, 318, 180, 28) : _btnTxt.Enabled = False
            _btnCsv.Text = "CSVを保存" : _btnCsv.SetBounds(200, 318, 140, 28) : _btnCsv.Enabled = False
            AddHandler _btnTxt.Click, AddressOf OnSaveTxt
            AddHandler _btnCsv.Click, AddressOf OnSaveCsv
            _txtReport.SetBounds(12, 356, 936, 230)
            _txtReport.Multiline = True : _txtReport.ScrollBars = ScrollBars.Both : _txtReport.ReadOnly = True : _txtReport.WordWrap = False
            Controls.AddRange(New Control() {_txtFolder, _btnBrowse, _btnRun, _list, _btnTxt, _btnCsv, _txtReport})
        End Sub
        Private Sub OnBrowse(sender As Object, e As EventArgs)
            Using dlg As New FolderBrowserDialog()
                dlg.Description = "PDFが入ったフォルダを選んでください"
                If dlg.ShowDialog() = DialogResult.OK Then _txtFolder.Text = dlg.SelectedPath
            End Using
        End Sub
        Private Sub OnRun(sender As Object, e As EventArgs)
            Try
                Dim folder As String = _txtFolder.Text.Trim()
                If folder = "" OrElse Not Directory.Exists(folder) Then
                    MessageBox.Show("対象フォルダを選んでください。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
                End If
                _reports = PdfFontParser.InspectFolder(folder)
                _list.Items.Clear()
                For Each r In _reports
                    If r.HasError Then
                        Dim it As New ListViewItem(r.FileName) : it.SubItems.Add("(エラー)") : it.SubItems.Add("") : it.SubItems.Add(r.ErrorMessage) : it.SubItems.Add("") : _list.Items.Add(it) : Continue For
                    End If
                    If r.Fonts.Count = 0 Then
                        Dim it As New ListViewItem(r.FileName) : it.SubItems.Add("(フォントなし/判定不可)") : it.SubItems.Add("") : it.SubItems.Add("判定不可") : it.SubItems.Add("") : _list.Items.Add(it) : Continue For
                    End If
                    For Each f In r.Fonts
                        Dim it As New ListViewItem(r.FileName) : it.SubItems.Add(f.DisplayName) : it.SubItems.Add(f.Subtype) : it.SubItems.Add(f.StatusLabel) : it.SubItems.Add(f.PagesText) : _list.Items.Add(it)
                    Next
                Next
                _txtReport.Text = ReportWriter.BuildTextReport(_reports, folder)
                _btnTxt.Enabled = True : _btnCsv.Enabled = True
            Catch ex As Exception
                MessageBox.Show("点検中にエラーが発生しました。" & Environment.NewLine & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub
        Private Sub OnSaveTxt(sender As Object, e As EventArgs)
            If _reports Is Nothing Then Return
            Using dlg As New SaveFileDialog()
                dlg.Filter = "テキストファイル (*.txt)|*.txt" : dlg.FileName = "pdf-font-report.txt"
                If dlg.ShowDialog() = DialogResult.OK Then File.WriteAllText(dlg.FileName, _txtReport.Text, New UTF8Encoding(True))
            End Using
        End Sub
        Private Sub OnSaveCsv(sender As Object, e As EventArgs)
            If _reports Is Nothing Then Return
            Using dlg As New SaveFileDialog()
                dlg.Filter = "CSVファイル (*.csv)|*.csv" : dlg.FileName = "pdf-font-report.csv"
                If dlg.ShowDialog() = DialogResult.OK Then File.WriteAllText(dlg.FileName, ReportWriter.BuildCsv(_reports), New UTF8Encoding(True))
            End Using
        End Sub
    End Class
End Namespace
