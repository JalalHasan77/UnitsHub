Imports Microsoft.VisualBasic
Imports System.Data.OleDb
Imports System.Data

Public Class clsCore

    Dim Udf As New GUDF
    Dim User As DataRow
    Dim Operation As DataRow

    Function Get_IBAN(ByVal lcAccount As String) As String
        Get_IBAN = Udf.getDataColumn(Udf.ICBS_CS, "Select CACC_RIB from BBSD_CUST_ACCOUNTS WHERE CACC_NUM='" + Right(lcAccount, 13) + "'")
    End Function

    Public Function GetUserDetail(ByVal lcUserID As String) As DataRow
        Dim rs As Data.DataRow = Udf.getDataRow(Udf.ICBS_CS, "select * from GBSS_USERS_DEFS where UDEF_CODE='" + lcUserID + "'")
        If IsNothing(rs) Then
            rs = Udf.getDataRow(Udf.ICBS_CS, "select * from GBSS_USERS_DEFS where UDEF_CODE='" + "U" + lcUserID + "'")
        End If
        If IsNothing(rs) Then
            rs = Udf.getDataRow(Udf.ICBS_CS, "select * from GBSS_USERS_DEFS where UDEF_CODE='" + "T" + lcUserID + "'")
        End If
        GetUserDetail = rs
    End Function

    Sub InitializeHost(ByVal lcUserID As String)
        User = GetUserDetail(lcUserID)
    End Sub

    Public Function GetOperationDetail(ByVal lcOperation As String) As DataRow
        Dim dt As DataTable = Udf.GetDataTable(Udf.ICBS_CS, "select * from BBSP_GENERATED_OPERATIONS_M where GOPM_CODE='" + lcOperation + "'")
        GetOperationDetail = dt.Rows(0)
    End Function

    Function Pass_Batch_Entry(ByVal P_OPRERATION As String,
                 ByVal lnLines As Integer,
                 ByVal lnLineNo As Integer,
                 ByVal lcAccount As String,
                 ByVal lcDrCr As String,
                 ByVal lnAmount As Double,
                 ByVal lcRefrence As String,
                 ByVal lcDescription As String,
                 ByRef lcErrorMsg As String,
                 ByRef lnTraNo As Integer) As Boolean

        'TODO remove this for live system============
        If Udf.Get_Server_Name().ToUpper = "LOCALHOST" Then
            'lnLineNo = 1
            'lnTraNo = "654321"
            'Pass_Batch_Entry = True
            'Exit Function
        End If

        ''end of to do ===============================

        Dim lcBusiness_Date As String = Udf.Get_Business_Date()
        Dim lcBusiness_Date_yyyyMMMdd As String = Format(CDate(lcBusiness_Date), "yyyy/MMM/dd")

        Operation = GetOperationDetail(P_OPRERATION)
        'Dim lcModule As String = Operation("MODL_CODE")
        'Dim lcSubModule As String = Operation("SMOD_CODE")
        Dim lcUserBranch As String = User("BRCH_CODE")
        Dim lcUserId As String = User("UDEF_CODE")
        'Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS_Prod)
        Dim oc As New OleDb.OleDbConnection(Udf.ICBS_Posting)
        oc.Open()
        Dim myCMD As OleDbCommand = New OleDbCommand("BS_MV.MV_INS_TRS_DETAIL", oc) '
        myCMD.CommandType = CommandType.StoredProcedure
        Dim V_LINE_NBR As Integer = lnLineNo


        Dim AccountComponenert As String()
        AccountComponenert = Split(lcAccount, "-")
        Dim lcPlainAccount As String = AccountComponenert(1)
        Dim lcBranch As String = AccountComponenert(0)


        Dim P_ACC_IND As Integer = 1
        Dim P_ACTP_TYPE As String = 588
        If Len(lcPlainAccount) = 9 Then
            P_ACC_IND = 2
        Else
            P_ACTP_TYPE = Val(Mid(lcPlainAccount, 7, 3))
        End If

        If lnTraNo = 0 Then
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = DBNull.Value
        Else
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = lnTraNo
        End If
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_BRCH", OleDbType.Numeric)).Value = Val(lcUserBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_GOPM_CODE", OleDbType.VarChar)).Value = P_OPRERATION
        myCMD.Parameters.Add(New OleDbParameter("P_TOT_LINES", OleDbType.Numeric)).Value = lnLines
        myCMD.Parameters.Add(New OleDbParameter("P_LINE_NBR", OleDbType.Numeric)).Value = V_LINE_NBR
        myCMD.Parameters.Add(New OleDbParameter("P_PRDT_CODE", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_ECOD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REF_MAIN", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_REFERENCE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_1", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_2", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_1", OleDbType.VarChar)).Value = "ICBS"
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_2", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_CACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_KEY", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_ACC_IND", OleDbType.Numeric)).Value = P_ACC_IND
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_BRCH_CODE", OleDbType.Numeric)).Value = Val(lcBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_CACC_NUM", OleDbType.VarChar)).Value = lcPlainAccount
        myCMD.Parameters.Add(New OleDbParameter("P_ACTP_TYPE", OleDbType.Numeric)).Value = P_ACTP_TYPE
        myCMD.Parameters.Add(New OleDbParameter("P_CURR_CODE", OleDbType.Numeric)).Value = 48
        myCMD.Parameters.Add(New OleDbParameter("P_CUST_ID", OleDbType.Numeric)).Value = 0
        'myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        'myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_AMNT", OleDbType.Numeric)).Value = lnAmount
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN", OleDbType.VarChar)).Value = lcDrCr
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_B_DESC", OleDbType.VarChar)).Value = lcDescription
        myCMD.Parameters.Add(New OleDbParameter("P_S_DESC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CHCK_NUM", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_CHK_ACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REFERENCE", OleDbType.VarChar)).Value = lcRefrence
        myCMD.Parameters.Add(New OleDbParameter("P_MARGIN_RATE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_VAL_DATE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_TRSH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_COMP_FLG", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_RSV_REF", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_NODE_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_PROGRAM_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_ERROR", OleDbType.VarChar, 200)).Value = ""
        myCMD.Parameters("P_TRS_NUM").Direction = ParameterDirection.InputOutput
        myCMD.Parameters("P_ERROR").Direction = ParameterDirection.InputOutput
        Pass_Batch_Entry = False
        Try
            myCMD.ExecuteScalar()
            lcErrorMsg = Udf.FixNull(myCMD.Parameters("P_ERROR").Value)
            If lcErrorMsg = "" Then
                lnTraNo = Val(Udf.FixNull(myCMD.Parameters("P_TRS_NUM").Value))
                Pass_Batch_Entry = True
            Else
                lnTraNo = -1
                Pass_Batch_Entry = False
            End If
        Catch ex As Exception
            Pass_Batch_Entry = False
            lnTraNo = -1
            lcErrorMsg = myCMD.Parameters("P_ERROR").Value + ":" + ex.Message
        End Try
        oc.Close()
    End Function

    Function Pass_Batch_Entry_XPOST(
             ByVal P_OPRERATION As String,
             ByVal lnLines As Integer,
             ByVal lnLineNo As Integer,
             ByVal lcAccount As String,
             ByVal lcDrCr As String,
             ByVal lnAmount As Double,
             ByVal lcRefrence As String,
             ByVal lcDescription1 As String,
             ByVal lcDescription2 As String,
             ByRef lcErrorMsg As String,
             ByRef lnTraNo As Integer) As Boolean

        Dim lcBusiness_Date As String = Udf.Get_Business_Date()
        Dim lcBusiness_Date_yyyyMMMdd As String = Format(CDate(lcBusiness_Date), "yyyy/MMM/dd")

        Operation = GetOperationDetail(P_OPRERATION)
        Dim lcUserBranch As String = User("BRCH_CODE")
        Dim lcUserId As String = User("UDEF_CODE")
'        Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS_Prod)
        Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS)
        oc.Open()
        Dim myCMD As OleDbCommand = New OleDbCommand("BS_MV.MV_INS_TRS_DETAIL", oc) '
        myCMD.CommandType = CommandType.StoredProcedure
        Dim V_LINE_NBR As Integer = lnLineNo
        Dim lcPlainAccount As String = Mid(Replace(lcAccount, "-", ""), 4)
        Dim lcBranch As String = Mid(Replace(lcAccount, "-", ""), 1, 3)
        Dim P_ACC_IND As Integer = 1
        Dim P_ACTP_TYPE As String = 588
        If Len(lcPlainAccount) = 9 Then
            P_ACC_IND = 2
        Else
            P_ACTP_TYPE = Val(Mid(lcPlainAccount, 7, 3))
        End If

        If lnTraNo = 0 Then
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = DBNull.Value
        Else
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = lnTraNo
        End If
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_BRCH", OleDbType.Numeric)).Value = Val(lcUserBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_GOPM_CODE", OleDbType.VarChar)).Value = P_OPRERATION
        myCMD.Parameters.Add(New OleDbParameter("P_TOT_LINES", OleDbType.Numeric)).Value = lnLines
        myCMD.Parameters.Add(New OleDbParameter("P_LINE_NBR", OleDbType.Numeric)).Value = V_LINE_NBR
        myCMD.Parameters.Add(New OleDbParameter("P_PRDT_CODE", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_ECOD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REF_MAIN", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_REFERENCE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_1", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_2", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_1", OleDbType.VarChar)).Value = "ICBS"
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_2", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_CACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_KEY", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_ACC_IND", OleDbType.Numeric)).Value = P_ACC_IND
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_BRCH_CODE", OleDbType.Numeric)).Value = Val(lcBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_CACC_NUM", OleDbType.VarChar)).Value = lcPlainAccount
        myCMD.Parameters.Add(New OleDbParameter("P_ACTP_TYPE", OleDbType.Numeric)).Value = P_ACTP_TYPE
        myCMD.Parameters.Add(New OleDbParameter("P_CURR_CODE", OleDbType.Numeric)).Value = 48
        myCMD.Parameters.Add(New OleDbParameter("P_CUST_ID", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_AMNT", OleDbType.Numeric)).Value = lnAmount
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN", OleDbType.VarChar)).Value = lcDrCr
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_B_DESC", OleDbType.VarChar)).Value = lcDescription1
        myCMD.Parameters.Add(New OleDbParameter("P_S_DESC", OleDbType.VarChar)).Value = lcDescription2
        myCMD.Parameters.Add(New OleDbParameter("P_CHCK_NUM", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_CHK_ACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REFERENCE", OleDbType.VarChar)).Value = lcRefrence
        myCMD.Parameters.Add(New OleDbParameter("P_MARGIN_RATE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_VAL_DATE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_TRSH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_COMP_FLG", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_RSV_REF", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_NODE_ID", OleDbType.VarChar)).Value = "XPOST"
        myCMD.Parameters.Add(New OleDbParameter("P_PROGRAM_ID", OleDbType.VarChar)).Value = "XPOST"
        myCMD.Parameters.Add(New OleDbParameter("P_ERROR", OleDbType.VarChar, 200)).Value = ""
        myCMD.Parameters("P_TRS_NUM").Direction = ParameterDirection.InputOutput
        myCMD.Parameters("P_ERROR").Direction = ParameterDirection.InputOutput
        Pass_Batch_Entry_XPOST = False
        Try
            myCMD.ExecuteScalar()
            lcErrorMsg = Udf.FixNull(myCMD.Parameters("P_ERROR").Value)
            If lcErrorMsg = "" Then
                lnTraNo = Val(Udf.FixNull(myCMD.Parameters("P_TRS_NUM").Value))
                Pass_Batch_Entry_XPOST = True
            Else
                lnTraNo = -1
                Pass_Batch_Entry_XPOST = False
            End If
        Catch ex As Exception
            Pass_Batch_Entry_XPOST = False
            lnTraNo = -1
            lcErrorMsg = myCMD.Parameters("P_ERROR").Value + ":" + ex.Message
        End Try
        oc.Close()
    End Function

    Function Pass_Batch_Entry_Fast(ByVal P_OPRERATION As String,
             ByVal lnLines As Integer,
             ByVal lnLineNo As Integer,
             ByVal lcAccount As String,
             ByVal lcDrCr As String,
             ByVal lnAmount As Double,
             ByVal lcRefrence As String,
             ByVal lcDescription As String,
             ByRef lcErrorMsg As String,
             ByRef lnTraNo As Integer,
             ByRef Operation As Data.DataRow,
             ByRef User As Data.DataRow,
             ByVal lcBusiness_Date As String) As Boolean

        'Dim lcBusiness_Date As String = Udf.Get_Business_Date()

        Dim lcBusiness_Date_yyyyMMMdd As String = Format(CDate(lcBusiness_Date), "yyyy/MMM/dd")

        'Operation = GetOperationDetail(P_OPRERATION)
        'Dim lcModule As String = Operation("MODL_CODE")
        'Dim lcSubModule As String = Operation("SMOD_CODE")
        Dim lcUserBranch As String = User("BRCH_CODE")
        Dim lcUserId As String = User("UDEF_CODE")
        'Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS_Prod)
        Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS)
        oc.Open()
        Dim myCMD As OleDbCommand = New OleDbCommand("BS_MV.MV_INS_TRS_DETAIL", oc) '
        myCMD.CommandType = CommandType.StoredProcedure
        Dim V_LINE_NBR As Integer = lnLineNo
        Dim lcPlainAccount As String = Mid(Replace(lcAccount, "-", ""), 4)
        Dim lcBranch As String = Mid(Replace(lcAccount, "-", ""), 1, 3)
        Dim P_ACC_IND As Integer = 1
        Dim P_ACTP_TYPE As String = 588
        If Len(lcPlainAccount) = 9 Then
            P_ACC_IND = 2
        Else
            P_ACTP_TYPE = Val(Mid(lcPlainAccount, 7, 3))
        End If

        If lnTraNo = 0 Then
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = DBNull.Value
        Else
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = lnTraNo
        End If
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_BRCH", OleDbType.Numeric)).Value = Val(lcUserBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_GOPM_CODE", OleDbType.VarChar)).Value = P_OPRERATION
        myCMD.Parameters.Add(New OleDbParameter("P_TOT_LINES", OleDbType.Numeric)).Value = lnLines
        myCMD.Parameters.Add(New OleDbParameter("P_LINE_NBR", OleDbType.Numeric)).Value = V_LINE_NBR
        myCMD.Parameters.Add(New OleDbParameter("P_PRDT_CODE", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_ECOD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REF_MAIN", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_REFERENCE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_1", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_2", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_1", OleDbType.VarChar)).Value = "ICBS"
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_2", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_CACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_KEY", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_ACC_IND", OleDbType.Numeric)).Value = P_ACC_IND
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_BRCH_CODE", OleDbType.Numeric)).Value = Val(lcBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_CACC_NUM", OleDbType.VarChar)).Value = lcPlainAccount
        myCMD.Parameters.Add(New OleDbParameter("P_ACTP_TYPE", OleDbType.Numeric)).Value = P_ACTP_TYPE
        myCMD.Parameters.Add(New OleDbParameter("P_CURR_CODE", OleDbType.Numeric)).Value = 48
        myCMD.Parameters.Add(New OleDbParameter("P_CUST_ID", OleDbType.Numeric)).Value = 0
        'myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        'myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_AMNT", OleDbType.Numeric)).Value = lnAmount
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN", OleDbType.VarChar)).Value = lcDrCr
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_B_DESC", OleDbType.VarChar)).Value = lcDescription
        myCMD.Parameters.Add(New OleDbParameter("P_S_DESC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CHCK_NUM", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_CHK_ACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REFERENCE", OleDbType.VarChar)).Value = lcRefrence
        myCMD.Parameters.Add(New OleDbParameter("P_MARGIN_RATE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_VAL_DATE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_TRSH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_COMP_FLG", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_RSV_REF", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_NODE_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_PROGRAM_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_ERROR", OleDbType.VarChar, 200)).Value = ""
        myCMD.Parameters("P_TRS_NUM").Direction = ParameterDirection.InputOutput
        myCMD.Parameters("P_ERROR").Direction = ParameterDirection.InputOutput
        Pass_Batch_Entry_Fast = False
        Try
            myCMD.ExecuteScalar()
            lcErrorMsg = Udf.FixNull(myCMD.Parameters("P_ERROR").Value)
            If lcErrorMsg = "" Then
                lnTraNo = Val(Udf.FixNull(myCMD.Parameters("P_TRS_NUM").Value))
                Pass_Batch_Entry_Fast = True
            Else
                lnTraNo = -1
                Pass_Batch_Entry_Fast = False
            End If
        Catch ex As Exception
            Pass_Batch_Entry_Fast = False
            lnTraNo = -1
            lcErrorMsg = myCMD.Parameters("P_ERROR").Value + ":" + ex.Message
        End Try
        oc.Close()
    End Function

    Function Pass_Batch_Entry_Test(ByVal P_OPRERATION As String,
             ByVal lnLines As Integer,
             ByVal lnLineNo As Integer,
             ByVal lcAccount As String,
             ByVal lcDrCr As String,
             ByVal lnAmount As Double,
             ByVal lcRefrence As String,
             ByVal lcDescription As String,
             ByRef lcErrorMsg As String,
             ByRef lnTraNo As Integer) As Boolean

        Dim lcBusiness_Date As String = Udf.Get_Business_Date()
        Dim lcBusiness_Date_yyyyMMMdd As String = Format(CDate(lcBusiness_Date), "yyyy/MMM/dd")

        Operation = GetOperationDetail(P_OPRERATION)
        'Dim lcModule As String = Operation("MODL_CODE")
        'Dim lcSubModule As String = Operation("SMOD_CODE")
        Dim lcUserBranch As String = User("BRCH_CODE")
        Dim lcUserId As String = User("UDEF_CODE")
        Dim oc As New OleDb.OleDbConnection(Udf.ICBS_CS)
        oc.Open()
        Dim myCMD As OleDbCommand = New OleDbCommand("BS_MV.MV_INS_TRS_DETAIL", oc) '
        myCMD.CommandType = CommandType.StoredProcedure
        Dim V_LINE_NBR As Integer = lnLineNo
        Dim lcPlainAccount As String = Mid(Replace(lcAccount, "-", ""), 4)
        Dim lcBranch As String = Mid(Replace(lcAccount, "-", ""), 1, 3)
        Dim P_ACC_IND As Integer = 1
        Dim P_ACTP_TYPE As String = 588
        If Len(lcPlainAccount) = 9 Then
            P_ACC_IND = 2
        Else
            P_ACTP_TYPE = Val(Mid(lcPlainAccount, 7, 3))
        End If

        If lnTraNo = 0 Then
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = DBNull.Value
        Else
            myCMD.Parameters.Add(New OleDbParameter("P_TRS_NUM", OleDbType.Numeric)).Value = lnTraNo
        End If
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_BRCH", OleDbType.Numeric)).Value = Val(lcUserBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_GOPM_CODE", OleDbType.VarChar)).Value = P_OPRERATION
        myCMD.Parameters.Add(New OleDbParameter("P_TOT_LINES", OleDbType.Numeric)).Value = lnLines
        myCMD.Parameters.Add(New OleDbParameter("P_LINE_NBR", OleDbType.Numeric)).Value = V_LINE_NBR
        myCMD.Parameters.Add(New OleDbParameter("P_PRDT_CODE", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_ECOD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REF_MAIN", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_REFERENCE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_1", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_CUR_RATE_2", OleDbType.Numeric)).Value = 1
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_1", OleDbType.VarChar)).Value = "ICBS"
        myCMD.Parameters.Add(New OleDbParameter("P_USER_ID_2", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_CACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN_KEY", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_ACC_IND", OleDbType.Numeric)).Value = P_ACC_IND
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_BRCH_CODE", OleDbType.Numeric)).Value = Val(lcBranch)
        myCMD.Parameters.Add(New OleDbParameter("P_TRSD_CACC_NUM", OleDbType.VarChar)).Value = lcPlainAccount
        myCMD.Parameters.Add(New OleDbParameter("P_ACTP_TYPE", OleDbType.Numeric)).Value = P_ACTP_TYPE
        myCMD.Parameters.Add(New OleDbParameter("P_CURR_CODE", OleDbType.Numeric)).Value = 48
        myCMD.Parameters.Add(New OleDbParameter("P_CUST_ID", OleDbType.Numeric)).Value = 0
        'myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        'myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = Format(Now, "yy-MMM-dd")
        myCMD.Parameters.Add(New OleDbParameter("P_OPR_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_VAL_DATE", OleDbType.VarChar)).Value = lcBusiness_Date_yyyyMMMdd
        myCMD.Parameters.Add(New OleDbParameter("P_AMNT", OleDbType.Numeric)).Value = lnAmount
        myCMD.Parameters.Add(New OleDbParameter("P_SIGN", OleDbType.VarChar)).Value = lcDrCr
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_ACCD_CODE2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_B_DESC", OleDbType.VarChar)).Value = lcDescription
        myCMD.Parameters.Add(New OleDbParameter("P_S_DESC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_CHCK_NUM", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_CHK_ACC", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_DOC_REFERENCE", OleDbType.VarChar)).Value = lcRefrence
        myCMD.Parameters.Add(New OleDbParameter("P_MARGIN_RATE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_CODE", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_AMNT", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_VAL_DATE", OleDbType.VarChar)).Value = ""
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_BRCH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_SRC_TRSH", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT1", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT2", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_CENTER3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_COST_AMNT3", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_INT_COMP_FLG", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_RSV_REF", OleDbType.Numeric)).Value = 0
        myCMD.Parameters.Add(New OleDbParameter("P_NODE_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_PROGRAM_ID", OleDbType.VarChar)).Value = "EBRS"
        myCMD.Parameters.Add(New OleDbParameter("P_ERROR", OleDbType.VarChar, 200)).Value = ""
        myCMD.Parameters("P_TRS_NUM").Direction = ParameterDirection.InputOutput
        myCMD.Parameters("P_ERROR").Direction = ParameterDirection.InputOutput
        Pass_Batch_Entry_Test = False
        Try
            myCMD.ExecuteScalar()
            lcErrorMsg = Udf.FixNull(myCMD.Parameters("P_ERROR").Value)
            If lcErrorMsg = "" Then
                lnTraNo = Val(Udf.FixNull(myCMD.Parameters("P_TRS_NUM").Value))
                Pass_Batch_Entry_Test = True
            Else
                lnTraNo = -1
                Pass_Batch_Entry_Test = False
            End If
        Catch ex As Exception
            Pass_Batch_Entry_Test = False
            lnTraNo = -1
            lcErrorMsg = myCMD.Parameters("P_ERROR").Value + ":" + ex.Message
        End Try
        oc.Close()
    End Function


End Class
