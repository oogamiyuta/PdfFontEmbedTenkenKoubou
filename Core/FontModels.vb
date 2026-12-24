Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Namespace Core
    Public Enum FontEmbedStatus
        Embedded
        SubsetEmbedded
        NotEmbedded
        StandardFont
        Unknown
    End Enum
    Public Class FontUsage
        Public Property FontResourceName As String = ""
        Public Property BaseFont As String = ""
        Public Property DisplayName As String = ""
        Public Property Subtype As String = ""
        Public Property Status As FontEmbedStatus = FontEmbedStatus.Unknown
        Public Property IsSubset As Boolean
        Public Property HasFontFile As Boolean
        Public Property IsStandard14 As Boolean
        Public Property Pages As New List(Of Integer)()
        Public ReadOnly Property StatusLabel As String
            Get
                Select Case Status
                    Case FontEmbedStatus.Embedded : Return "埋め込みあり"
                    Case FontEmbedStatus.SubsetEmbedded : Return "サブセット埋め込み"
                    Case FontEmbedStatus.NotEmbedded : Return "未埋め込み"
                    Case FontEmbedStatus.StandardFont : Return "標準フォント依存"
                    Case Else : Return "判定不可"
                End Select
            End Get
        End Property
        Public ReadOnly Property PagesText As String
            Get
                Dim parts As New List(Of String)()
                For Each p In Pages : parts.Add(p.ToString()) : Next
                Return String.Join(", ", parts)
            End Get
        End Property
    End Class
    Public Class PdfFontReport
        Public Property FilePath As String = ""
        Public Property FileName As String = ""
        Public Property PageCount As Integer
        Public Property Fonts As New List(Of FontUsage)()
        Public Property ErrorMessage As String = Nothing
        Public ReadOnly Property HasError As Boolean
            Get
                Return ErrorMessage IsNot Nothing
            End Get
        End Property
        Public ReadOnly Property HasProblem As Boolean
            Get
                For Each f In Fonts
                    If f.Status = FontEmbedStatus.NotEmbedded OrElse f.Status = FontEmbedStatus.StandardFont Then Return True
                Next
                Return False
            End Get
        End Property
    End Class
End Namespace
