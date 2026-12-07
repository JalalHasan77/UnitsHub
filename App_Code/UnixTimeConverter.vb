Imports Microsoft.VisualBasic

Public Class strDate2DateConverter
    Private _Date2StrDate As Date2StrDate
    Private _StrDate2Date As StrDate2Date

    Default Public ReadOnly Property Direct(ByVal yyyyMMdd As String) As strDate2DateConverter
        Get
            Return New strDate2DateConverter(yyyyMMdd)
        End Get
    End Property

    Default Public ReadOnly Property Direct(ByVal lcDate As Date) As strDate2DateConverter
        Get
            Return New strDate2DateConverter(lcDate)
        End Get
    End Property


    Sub New()

    End Sub

    Sub New(ByVal yyyyMMdd As String)
        _StrDate2Date = New StrDate2Date(yyyyMMdd)
    End Sub

    Sub New(ByVal lcDate As Date)
        _Date2StrDate = New Date2StrDate(lcDate)
    End Sub


    Public ReadOnly Property Date2StrDate As Date2StrDate
        Get
            Return _Date2StrDate
        End Get
    End Property

    Public ReadOnly Property StrDate2Date As StrDate2Date
        Get
            Return _StrDate2Date
        End Get
    End Property

End Class

Public Class Date2StrDate
    Dim _Date As DateTime
    Sub New(ByVal lcDate As DateTime)
        Me._Date = lcDate
    End Sub

    Public ReadOnly Property as_yyyyMMdd() As String
        Get
            Return _Date.ToString("yyyy-MM-dd")
        End Get
    End Property
End Class

Public Class StrDate2Date
    Dim _yyyyMMdd As String
    Sub New(ByVal yyyyMMdd As String)
        Me._yyyyMMdd = yyyyMMdd
    End Sub

    Public ReadOnly Property asDate() As Date
        Get
            Return Date.ParseExact(Me._yyyyMMdd, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        End Get
    End Property

End Class

Public Class UnixTimeConverter
    Private _Unix2Date As Unix2Date
    Private _Date2Unix As Date2Unix

    Default Public ReadOnly Property Direct(ByVal lcDate As Long) As UnixTimeConverter
        Get
            Return New UnixTimeConverter(lcDate)
        End Get
    End Property

    Default Public ReadOnly Property Direct(ByVal UnixDate As String) As UnixTimeConverter
        Get
            Return New UnixTimeConverter(UnixDate)
        End Get
    End Property

    Default Public ReadOnly Property Direct(ByVal lcDate As DateTime) As UnixTimeConverter
        Get
            Return New UnixTimeConverter(lcDate)
        End Get
    End Property

    Sub New()

    End Sub

    Private Sub New(ByVal lcDate As Long)
        _Unix2Date = New Unix2Date(lcDate)
    End Sub
    Sub New(ByVal lcDate As DateTime)
        _Date2Unix = New Date2Unix(lcDate)
    End Sub

    Sub New(ByVal UnixDate As String)
        _Unix2Date = New Unix2Date(UnixDate)
    End Sub


    Public ReadOnly Property Unix2Date As Unix2Date
        Get
            Return _Unix2Date
        End Get
    End Property

    Public ReadOnly Property Date2Unix As Date2Unix
        Get
            Return _Date2Unix
        End Get
    End Property

End Class


Public Class Unix2Date
    Private _lcDate As Long

    Public Sub New(ByVal UnixDate As String)
        _lcDate = CLng(UnixDate)
    End Sub

    Public ReadOnly Property asDateTime() As DateTime
        Get
            Return UnixTimestampToDateTime(_lcDate)
        End Get
    End Property

    Public ReadOnly Property asString() As String
        Get
            Return UnixTimestampToDateTime(_lcDate).ToString
        End Get
    End Property

    Public ReadOnly Property toFormat(ByVal format As String) As String
        Get
            Return UnixTimestampToDateTime(_lcDate).ToString(format)
        End Get
    End Property


    Public ReadOnly Property asYYYYMMDD(Optional Delimiter As String = "") As String
        Get
            Return UnixTimestampToDateTime(_lcDate).ToString("yyyy" & Delimiter & "MM" & Delimiter & "dd")
        End Get
    End Property

    Public ReadOnly Property asYYYYMMDD_HHmmSS(Optional dateDelimiter As String = "",
                                               Optional dateTimeDelimiter As String = "",
                                               Optional TimeDelimiter As String = "") As String
        Get
            Return UnixTimestampToDateTime(_lcDate).ToString("yyyy" & dateDelimiter & "MM" & dateDelimiter & "dd" & dateTimeDelimiter & "HH" & TimeDelimiter & "mm" & TimeDelimiter & "ss")
        End Get
    End Property

    Private Function UnixTimestampToDateTime(ByVal _UnixTimeStamp As Long) As DateTime
        Return (New DateTime(1970, 1, 1, 0, 0, 0)).AddSeconds(_UnixTimeStamp)
    End Function
End Class

Public Class Date2Unix
    Private _lcDate As DateTime

    Private Function DateTimeToUnixTimestamp(ByVal _DateTime As DateTime) As Long
        Dim _UnixTimeSpan As TimeSpan = (_DateTime.Subtract(New DateTime(1970, 1, 1, 0, 0, 0)))
        Return CLng(Fix(_UnixTimeSpan.TotalSeconds))
    End Function

    Sub New(ByVal lcDate As Date)
        _lcDate = lcDate
    End Sub

    Public ReadOnly Property asLong() As Long
        Get
            Return DateTimeToUnixTimestamp(_lcDate)
        End Get
    End Property

    Public ReadOnly Property asInteget() As Integer
        Get
            Return CInt(Me.asLong)
        End Get
    End Property

    Public ReadOnly Property asString() As String
        Get
            Return CStr(Me.asLong)
        End Get
    End Property
End Class

