Imports System.Data
Imports System.DateTime
Imports System.Drawing
Imports System.Globalization

Partial Class ReserveUnit
    Inherits System.Web.UI.Page
    Private encryNdecry As New EncryDecry

    Private Sub ReserveUnit_Load(sender As Object, e As EventArgs) Handles Me.Load
        ' Read-only in the browser, but still posted back so the picked date reaches the server
        txtReservationDate.Attributes("readonly") = "readonly"

        If Not Page.IsPostBack Then
            gvPayments.ShowHeaderWhenEmpty = True
            Dim NeedsPayment As String = Request("NeedsPayment")


            lblPID.Text = Request("NodeID")
            lblPRJID.Text = Request("ProjectId")
            lblSTATEID.Text = Request("STATEID")
            lblActionID.Text = Request("ActionId")

            ' Project Customer No, kept in a hidden label so it survives postbacks
            lblProjCustNo.Text = GetProjectCustomerNo()


            txtReservationDate.Text = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)

            ' NEED_PAYMENT: 1 = payment needed (show the panel), 0 / missing = no payment (hide it)
            pnlPayments.Visible = IsPaymentNeeded(NeedsPayment)

            ' Fresh start every time: nothing from an earlier reservation of this unit
            ' (customer, account, comments) is loaded. The form stays disabled until a
            ' customer is picked with "Customer / CPR:" or "Add New Customer".
            ' (LoadCustomerFromProperties is kept below, no longer called.)
            lblCID.Text = ""
            txtAccount.Text = ""
            txtComments.Text = ""

            ' ...and no payment links left over from earlier reservations of this unit:
            ' they are removed, so "Link a payment" starts again at the plan's 1st payment
            ViewState("ClearedPaymentNums") = ClearPreviousPaymentLinks()

            ' Remember the customer the form opened with, so Save can tell whether a
            ' different customer was assigned during this visit.
            ViewState("OriginalCID") = lblCID.Text
            ViewState("PaymentAssigned") = False
            ViewState("LinkedPaymentNums") = New List(Of String)
            ViewState("ForgottenPaymentNums") = New List(Of String)
            BindPayments()
        End If

        ' The LinkPayment popup is registered in UpdateControlsEnabledState, and only
        ' once a customer is selected - see RegisterLinkPaymentPopup.


        Dim MemberListParameters As New clsListProperties
        With MemberListParameters
            .ItemsSQL = "Select ID, NAME, NATIONALID from UNITSHUB_CONTACTS "
            .CheckedItemsSQL = ""
            .FormTitle = "Select Customer"
            .ColumnHideAndShow = "YNN"
            .EditableColumns = "NNN"
            .ColumnsWidth = New Double() {3, 1}
            .HoverableList = "Y"
        End With
        Dim SelectMembersParameters As String = encryNdecry.EncryptObject(Of clsListProperties)(MemberListParameters)


        ' "Customer / CPR:" link = Select Existing Customer
        VendorPopupHelper.RegisterVendorPopup(Me,
                                      lnkSelectCustomer,
                                      "SelectOneItemFromListMultiColumns.aspx?Parameters=" & Server.UrlEncode(SelectMembersParameters),
                                      400,
                                      500,
                                      PopupPlacement.Center,
                                      "Select Adj",
                                      VendorPopupHelper.PopupDisplayMode.FrameOnly,
                                      "SelectedCustomer")

        ' "Add New Customer" link above the CPR box
        VendorPopupHelper.RegisterVendorPopup(Me,
                              lnkAddNewCustomer,
                              "ContactMaintenance.aspx?mode=New&isDialogue=yes",
                              950,
                              750,
                              PopupPlacement.Center,
                              "Select Adj",
                              VendorPopupHelper.PopupDisplayMode.FrameOnly,
                              "SelectedCustomer")

        UpdateControlsEnabledState()

    End Sub

    ''' <summary>
    ''' Everything on the form is disabled - except lnkAddNewCustomer and
    ''' lnkSelectCustomer ("Customer / CPR:"), which always stay enabled - until a customer has
    ''' actually been picked (lblCID.Text is set). Call this again any time lblCID.Text
    ''' changes, since Load runs before that change and won't see it otherwise.
    ''' </summary>
    Private Sub UpdateControlsEnabledState()
        Dim HasCustomer As Boolean = Not String.IsNullOrEmpty(lblCID.Text)

        txtCustomerName.Enabled = HasCustomer
        txtCustomerCPR.Enabled = HasCustomer
        lnkLinkAccount.Enabled = HasCustomer
        txtAccount.Enabled = HasCustomer
        ddlReservedBy.Enabled = HasCustomer
        lnkLinkPayment.Enabled = HasCustomer
        If HasCustomer Then
            ' Undo our own block from an earlier request (OnClientClick is kept in
            ' ViewState) before the popup helper attaches its click handling
            If lnkLinkPayment.OnClientClick = "return false;" Then lnkLinkPayment.OnClientClick = ""
            RegisterLinkPaymentPopup()
        Else
            ' Enabled = False alone doesn't stop it: ASP.NET still renders the link's
            ' onclick, and that's what opens the popup. Drop it and block the click.
            lnkLinkPayment.Attributes.Remove("onclick")
            lnkLinkPayment.OnClientClick = "return false;"
        End If
        gvPayments.Enabled = HasCustomer
        txtReservationDate.Enabled = HasCustomer
        btnReservationDate.Disabled = Not HasCustomer   ' HtmlButton uses Disabled, not Enabled
        txtComments.Enabled = HasCustomer
        btnSave.Enabled = HasCustomer
        btnCancel.Enabled = HasCustomer

        ' Accounts of the SELECTED customer (was a hard-coded CPR '770502083', so every
        ' customer was shown that one person's accounts).
        Dim CustomerCPR As String = GetSelectedCustomerCPR().Replace("'", "''")
        Dim A As String = "Select  BRCH_CODE || '-' || CACC_NUM as ID from BBSD_CUST_ACCOUNTS@ICBS where CACC_S_NAME = '" & CustomerCPR & "' and CUST_ID = '" &
                        lblProjCustNo.Text.Trim().Replace("'", "''") & "'"

        Dim AccountListParameters As New clsListProperties
        With AccountListParameters
            ' "as ID": lnkLinkAccount_Click reads the picked row with row("ID")
            .ItemsSQL = "Select BRCH_CODE || '-' || CACC_NUM as ID from BBSD_CUST_ACCOUNTS@ICBS where CACC_S_NAME = '" & CustomerCPR & "' and CUST_ID = '" &
                        lblProjCustNo.Text.Trim().Replace("'", "''") & "'"
            '.ItemsSQL = "Select T3.BRCH_CODE ||'-'|| T3.CACC_NUM  as ID, '' as PropertyRef,T3.CUST_ID from bbsd_physical_persons@ICBS T1 " &
            '    " Left Join bbsd_cust_members@ICBS T2 on T1.PHPR_ID=T2.CUSM_ID " &
            '    " Left Join BBSD_CUST_ACCOUNTS@ICBS T3 on T2.CUST_ID=T3.CUST_ID WHERE PHPR_NATIONAL_NBR='" & CustomerCPR & "'" &
            '    "  and T3.actp_type || T3.BRCH_CODE in (Select AccountType || Branch  from UNITSHUB_AccountBranchProjects)"



            .CheckedItemsSQL = ""
            .FormTitle = "Select Account"
            .ColumnHideAndShow = "NNN"
            .EditableColumns = "NNN"
            .ColumnsWidth = New Double() {3, 1}
            .HoverableList = "Y"
        End With
        Dim SelectAccountParameters As String = encryNdecry.EncryptObject(Of clsListProperties)(AccountListParameters)


        VendorPopupHelper.RegisterVendorPopup(Me,
                                      lnkLinkAccount,
                                      "SelectOneItemFromListMultiColumns.aspx?Parameters=" & Server.UrlEncode(SelectAccountParameters),
                                      400,
                                      500,
                                      PopupPlacement.Center,
                                      "Select Adj",
                                      VendorPopupHelper.PopupDisplayMode.FrameOnly,
                                      "SelectedAccount")



    End Sub
    ''' <summary>
    ''' CPR of the selected customer: the CPR box if it's filled, otherwise looked up from
    ''' UNITSHUB_CONTACTS by lblCID (the boxes stay empty when the form opens - see
    ''' LoadCustomerFromProperties). "" when no customer is selected.
    ''' </summary>
    Private Function GetSelectedCustomerCPR() As String
        Dim Cpr As String = txtCustomerCPR.Text.Trim()
        If Cpr <> "" OrElse String.IsNullOrWhiteSpace(lblCID.Text) Then Return Cpr

        Return Convert.ToString(DB.RetreiveScalarSTRING(EBDB,
            "SELECT NATIONALID FROM UNITSHUB_CONTACTS WHERE ID = '" & lblCID.Text.Trim().Replace("'", "''") & "'")).Trim()
    End Function

    ''' <summary>
    ''' Project Customer No: VALUE_TEXT of attribute DISPLAY_ORDER 004 on the project's
    ''' root node (NODE_TYPE_ID 000) for this form's project (lblPRJID).
    ''' "" when the project or the value is missing.
    ''' </summary>
    Private Function GetProjectCustomerNo() As String
        If String.IsNullOrWhiteSpace(lblPRJID.Text) Then Return ""

        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT NAV.VALUE_TEXT "
        SQL = SQL + vbCrLf + " FROM   UNITSHUB_NODES N "
        SQL = SQL + vbCrLf + " JOIN   UNITSHUB_NODE_ATTRIBUTE_VALUE NAV "
        SQL = SQL + vbCrLf + "        ON NAV.NODE_ID = N.NODE_ID "
        SQL = SQL + vbCrLf + " WHERE  N.PROJECT_ID      = '" & lblPRJID.Text.Trim().Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "   AND  N.NODE_TYPE_ID    = '000' "
        SQL = SQL + vbCrLf + "   AND  NAV.DISPLAY_ORDER = '004' "
        SQL = SQL + vbCrLf + "   AND  ROWNUM = 1 "

        Return Convert.ToString(DB.RetreiveScalarSTRING(EBDB, SQL)).Trim()
    End Function

    Private LinkPaymentPopupRegistered As Boolean = False

    ''' <summary>
    ''' Hooks the LinkPayment dialogue to lnkLinkPayment. Called from
    ''' UpdateControlsEnabledState only when a customer is selected, so the link
    ''' can't open the dialogue while lblCID is empty. Registers at most once per request.
    ''' </summary>
    Private Sub RegisterLinkPaymentPopup()
        If LinkPaymentPopupRegistered Then Exit Sub
        LinkPaymentPopupRegistered = True

        VendorPopupHelper.RegisterVendorPopup(Me,
                                      lnkLinkPayment,
                                      "LinkPayment.aspx?ProjectID=" & lblPRJID.Text,
                                      1100,
                                      900,
                                      PopupPlacement.Center,
                                      "Link Payment",
                                      VendorPopupHelper.PopupDisplayMode.Standard,
                                      "SelectedPayment")
    End Sub

    Protected Sub lnkSelectCustomer_Click(sender As Object, e As EventArgs) Handles lnkSelectCustomer.Click, lnkAddNewCustomer.Click
        Dim SelectedPayment As List(Of Dictionary(Of String, Object)) =
        TryCast(VendorPopupHelper.GetPopupReturnValue(Me, "SelectedCustomer"),
                List(Of Dictionary(Of String, Object)))

        If SelectedPayment Is Nothing OrElse SelectedPayment.Count = 0 Then Exit Sub

        Dim row As Dictionary(Of String, Object) = SelectedPayment(0)
        txtCustomerName.Text = Convert.ToString(row("NAME"))
        txtCustomerCPR.Text = Convert.ToString(row("NATIONALID"))
        lblCID.Text = Convert.ToString(row("ID"))

        UpdateControlsEnabledState()
        BindPayments()
    End Sub
    Protected Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        ' TODO: validate and save the reservation.
        ' Customer ID : lblCID.Text
        ' Customer     : txtCustomerName.Text / txtCustomerCPR.Text
        ' Reserved by  : ddlReservedBy.SelectedValue
        ' Date         : txtReservationDate.Text  (yyyy-MM-dd)
        ' Comments     : txtComments.Text
        '=====================================================================
        '=====================================================================
        ' Use the key the opener passed in (?vpKey=...) so the opener can read the
        ' result back with the same key it registered the popup with.
        'Dim RowValues As New Dictionary(Of String, Object)
        Dim SelectedCustomer As New Dictionary(Of String, Object)
        'SelectedCustomer.Add("NAME", "Roqaya and Elmeera")
        'SelectedCustomer.Add("NATIONALID", "770110266")
        SelectedCustomer.Add("CONTACT_ID", lblCID.Text)
        SelectedCustomer.Add("COMMENTS", txtComments.Text)
        SelectedCustomer.Add("ACCOUNT", txtAccount.Text)

        ' ChangeStatus = True only when a customer is selected AND every required
        ' payment-plan line is linked; otherwise False.
        Dim ChangeStatus As Boolean = Not String.IsNullOrWhiteSpace(lblCID.Text) AndAlso AreAllRequiredPaymentsLinked()
        SelectedCustomer.Add("ChangeStatus", If(ChangeStatus, "True", "False"))

        ' Why not, for MainPage's message
        Dim ChangeStatusReason As String = ""
        If String.IsNullOrWhiteSpace(lblCID.Text) Then
            ChangeStatusReason = "no customer was selected"
        ElseIf Not ChangeStatus Then
            ChangeStatusReason = "not every required payment of the unit's payment plan is linked" &
                                 If(String.IsNullOrWhiteSpace(getPaymentPlan()), " (the unit has no payment plan)", "")
        End If
        SelectedCustomer.Add("ChangeStatusReason", ChangeStatusReason)

        ' InsertHistory = True only when something was assigned during this visit:
        '   - a customer different from the one the form opened with, or
        '   - at least one payment linked with lnkLinkPayment.
        ' MainPage.LinkButton3_Command writes the UNITSHUB_UNITSHISTORY row only when True.
        Dim CustomerAssigned As Boolean = Not String.IsNullOrWhiteSpace(lblCID.Text) AndAlso
                                          lblCID.Text <> Convert.ToString(ViewState("OriginalCID"))
        Dim PaymentAssigned As Boolean = (ViewState("PaymentAssigned") IsNot Nothing AndAlso CBool(ViewState("PaymentAssigned")))
        Dim ForgottenNums As List(Of String) = TryCast(ViewState("ForgottenPaymentNums"), List(Of String))
        Dim PaymentForgotten As Boolean = (ForgottenNums IsNot Nothing AndAlso ForgottenNums.Count > 0)
        Dim ClearedNums As List(Of String) = TryCast(ViewState("ClearedPaymentNums"), List(Of String))
        Dim PaymentsCleared As Boolean = (ClearedNums IsNot Nothing AndAlso ClearedNums.Count > 0)
        SelectedCustomer.Add("InsertHistory", If(CustomerAssigned OrElse PaymentAssigned OrElse PaymentForgotten OrElse PaymentsCleared, "True", "False"))

        ' Summary of what was assigned during this visit; MainPage saves it into
        ' UNITSHUB_UNITSHISTORY.SUMMARY
        Dim Summary As New List(Of String)
        If PaymentsCleared Then
            Summary.Add("Previous payment links removed (Payment No. " & String.Join(", ", ClearedNums) & ").")
        End If
        If CustomerAssigned Then
            Summary.Add("Customer " & lblCID.Text & " is assigned")
        End If
        Dim LinkedNums As List(Of String) = TryCast(ViewState("LinkedPaymentNums"), List(Of String))
        If LinkedNums IsNot Nothing Then
            For Each PaymentNum As String In LinkedNums
                Summary.Add("Payment No. " & PaymentNum & " is assigned.")
            Next
        End If
        If PaymentForgotten Then
            For Each PaymentNum As String In ForgottenNums
                Summary.Add("Payment No. " & PaymentNum & " is removed.")
            Next
        End If
        SelectedCustomer.Add("Summary", Summary)

        ' Keep the linked account in UNITSHUB_CUSTOMERPROPERTIES.UNIT_ACCOUNT, where
        ' AutoTransfer reads it as the Pre Sales Account (see SaveUnitAccount)
        Try
            SaveUnitAccount()
        Catch ex As Exception
            ShowPaymentMessage("The account could not be saved: " & ex.Message)
            Exit Sub
        End Try

        Dim SelectedItems As New List(Of Dictionary(Of String, Object))
        SelectedItems.Add(SelectedCustomer)

        Dim ReturnKey As String = VendorPopupHelper.GetPopupReturnKey(Me)

        VendorPopupHelper.RegisterPopupSelectionAndClose(
                                    page:=Me,
                                    returnValue:=SelectedItems,
                                    startupScriptKey:=ReturnKey,
                                    skipPostBack:=False)

    End Sub
    ''' <summary>
    ''' Fresh start for payments: every ACTIVE UNITSHUB_PAYMENTS row of this unit (any
    ''' customer - links left over from earlier reservations) is set to ACTIVE = 'N'.
    ''' All the payment logic only uses ACTIVE = 'Y' rows, so to it they are gone, and the
    ''' next "Link a payment" takes the plan's 1st line again. The rows themselves stay, so
    ''' history entries that name their PAYMENT_ID still resolve.
    ''' Runs ONLY when the unit is Vacant (state 0000, or a status named "Vacant ..."), so
    ''' an action that reuses this form on a Sold unit can never remove real payments.
    ''' Returns the PAYMENT_IDs it removed (for the history Summary on Save).
    ''' </summary>
    Private Function ClearPreviousPaymentLinks() As List(Of String)
        Dim Cleared As New List(Of String)
        If String.IsNullOrWhiteSpace(lblPID.Text) OrElse Not IsUnitVacant() Then Return Cleared

        Dim safeNode As String = lblPID.Text.Trim().Replace("'", "''")
        Dim DT As DataTable = GetDataTable(EBDB,
            "SELECT PAYMENT_ID FROM UNITSHUB_PAYMENTS WHERE NODE_ID = '" & safeNode & "' AND ACTIVE = 'Y' ORDER BY PAYMENT_ID")
        If DT Is Nothing OrElse DT.Rows.Count = 0 Then Return Cleared

        For Each r As DataRow In DT.Rows
            Cleared.Add(Convert.ToString(r("PAYMENT_ID")).Trim())
        Next

        DB.ExecuteNonQuery(EBDB_CS,
            "UPDATE UNITSHUB_PAYMENTS SET ACTIVE = 'N' WHERE NODE_ID = '" & safeNode & "' AND ACTIVE = 'Y'")
        Return Cleared
    End Function

    ''' <summary>
    ''' True when the unit's status (STATEID passed by MainPage, i.e. the unit's real
    ''' status) is Vacant: STATE_ID 0000, or its name in UNITSHUB_PROJECTSTATUS starts
    ''' with "Vacant".
    ''' </summary>
    Private Function IsUnitVacant() As Boolean
        Dim st As String = lblSTATEID.Text.Trim()
        If st = "" Then Return False
        If st = "0000" Then Return True

        Dim name As String = Convert.ToString(DB.RetreiveScalarSTRING(EBDB,
            "SELECT STATUS FROM UNITSHUB_PROJECTSTATUS WHERE PROJECT_ID = '" & lblPRJID.Text.Trim().Replace("'", "''") &
            "' AND STATE_ID = '" & st.Replace("'", "''") & "'")).Trim()
        Return name.StartsWith("Vacant", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>
    ''' Writes txtAccount into UNITSHUB_CUSTOMERPROPERTIES.UNIT_ACCOUNT of this unit +
    ''' customer's row (NODE_ID + CONTACT_ID), so AutoTransfer shows it as the Pre Sales
    ''' Account. Only UPDATEs an existing row: a brand-new customer's row is created by
    ''' MainPage from the "ACCOUNT" value returned on Save. Does nothing when no
    ''' account is linked, so an existing account is never blanked.
    ''' </summary>
    Private Sub SaveUnitAccount()
        Dim Account As String = txtAccount.Text.Trim()
        If Account = "" OrElse String.IsNullOrWhiteSpace(lblPID.Text) OrElse String.IsNullOrWhiteSpace(lblCID.Text) Then Exit Sub

        DB.ExecuteNonQuery(EBDB_CS,
            "UPDATE UNITSHUB_CUSTOMERPROPERTIES " &
            "SET UNIT_ACCOUNT = '" & Account.Replace("'", "''") & "' " &
            "WHERE NODE_ID = '" & lblPID.Text.Trim().Replace("'", "''") & "' " &
            "AND CONTACT_ID = '" & lblCID.Text.Trim().Replace("'", "''") & "'")
    End Sub

    ''' <summary>
    ''' True when every required payment line for this action's payment plan is linked:
    ''' each UNITSHUB_ACT_PAY_PLN_DETAILS row for this PROJECT_ID / STATUS_ID /
    ''' ACTION_ID / PLAN_ID has an ACTIVE UNITSHUB_PAYMENTS row for this NODE_ID and
    ''' CONTACT_ID with the same PLAN_ID and SEQ = DETAIL_ID.
    '''   - No customer selected                  -> False
    '''   - Action doesn't need payment           -> True
    '''   - Payment needed but unit has no plan   -> False
    '''   - Plan has no required lines configured -> True (nothing to link)
    ''' </summary>
    Private Function AreAllRequiredPaymentsLinked() As Boolean
        If String.IsNullOrWhiteSpace(lblCID.Text) Then Return False
        If Not pnlPayments.Visible Then Return True

        Dim PlanId As String = getPaymentPlan()
        If String.IsNullOrWhiteSpace(PlanId) Then Return False

        Dim RequiredFilter As String = ""
        RequiredFilter = RequiredFilter + vbCrLf + " FROM   UNITSHUB_ACT_PAY_PLN_DETAILS L "
        RequiredFilter = RequiredFilter + vbCrLf + " WHERE  L.PROJECT_ID = '" & lblPRJID.Text.Replace("'", "''") & "' "
        RequiredFilter = RequiredFilter + vbCrLf + "   AND  L.STATUS_ID  = '" & lblSTATEID.Text.Replace("'", "''") & "' "
        RequiredFilter = RequiredFilter + vbCrLf + "   AND  L.ACTION_ID  = '" & lblActionID.Text.Replace("'", "''") & "' "
        RequiredFilter = RequiredFilter + vbCrLf + "   AND  L.PLAN_ID    = '" & PlanId.Replace("'", "''") & "' "

        Dim RequiredCount As Integer = 0
        Integer.TryParse(DB.RetreiveScalarSTRING(EBDB, "SELECT COUNT(*) " & RequiredFilter), RequiredCount)
        If RequiredCount = 0 Then Return True

        ' Required lines that have no linked payment yet
        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT COUNT(*) " & RequiredFilter
        SQL = SQL + vbCrLf + "   AND  NOT EXISTS ( "
        SQL = SQL + vbCrLf + "         SELECT 1 FROM UNITSHUB_PAYMENTS P "
        SQL = SQL + vbCrLf + "         WHERE  P.ACTIVE     = 'Y' "
        SQL = SQL + vbCrLf + "           AND  P.NODE_ID    = '" & lblPID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "           AND  P.CONTACT_ID = '" & lblCID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "           AND  P.PLAN_ID    = L.PLAN_ID "
        SQL = SQL + vbCrLf + "           AND  P.SEQ        = L.DETAIL_ID "
        SQL = SQL + vbCrLf + "       ) "

        Dim MissingCount As Integer = -1
        If Not Integer.TryParse(DB.RetreiveScalarSTRING(EBDB, SQL), MissingCount) Then Return False

        Return MissingCount = 0
    End Function

    ''' <summary>
    ''' PAYMENT_ID of the ACTIVE UNITSHUB_PAYMENTS row just linked for this unit,
    ''' customer, plan and SEQ (the highest one, in case of older duplicates).
    ''' </summary>
    Private Function GetLinkedPaymentId(PlanId As String, Seq As String) As String
        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT PAYMENT_ID FROM ( "
        SQL = SQL + vbCrLf + "     SELECT PAYMENT_ID "
        SQL = SQL + vbCrLf + "     FROM   UNITSHUB_PAYMENTS "
        SQL = SQL + vbCrLf + "     WHERE  ACTIVE     = 'Y' "
        SQL = SQL + vbCrLf + "       AND  NODE_ID    = '" & lblPID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "       AND  CONTACT_ID = '" & lblCID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "       AND  PLAN_ID    = '" & If(PlanId, "").Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "       AND  SEQ        = '" & If(Seq, "").Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "     ORDER BY PAYMENT_ID DESC "
        SQL = SQL + vbCrLf + " ) WHERE ROWNUM = 1 "

        Return Convert.ToString(DB.RetreiveScalarSTRING(EBDB, SQL)).Trim()
    End Function

    Protected Sub lnkLinkPayment_Click(sender As Object, e As EventArgs) Handles lnkLinkPayment.Click
        lblPaymentMessage.Text = ""

        Dim SelectedPayment As List(Of Dictionary(Of String, Object)) =
        TryCast(VendorPopupHelper.GetPopupReturnValue(Me, "SelectedPayment"),
                List(Of Dictionary(Of String, Object)))

        If SelectedPayment Is Nothing OrElse SelectedPayment.Count = 0 Then Exit Sub   ' dialogue closed without a selection
        Dim Row As Dictionary(Of String, Object) = SelectedPayment(0)

        Dim PaymentPlan As String = Convert.ToString(getPaymentPlan()).Trim()
        If String.IsNullOrEmpty(PaymentPlan) Then
            ShowPaymentMessage("This unit has no payment plan, so the payment can't be linked.")
            Exit Sub
        End If

        ' The next payment-plan line item this unit doesn't already have a linked
        ' (ACTIVE) UNITSHUB_PAYMENTS row for - e.g. if SEQ 1/2 are already linked,
        ' this is SEQ 3.
        Dim NextDetail As DataTable = GetNextPlanDetail(PaymentPlan)
        If NextDetail Is Nothing OrElse NextDetail.Rows.Count = 0 Then
            ShowPaymentMessage("All payments of plan " & PaymentPlan & " are already linked.")
            Exit Sub
        End If
        Dim DetailRow As DataRow = NextDetail.Rows(0)

        ' Values from the LinkPayment dialogue (key lookup ignores case, and accepts
        ' the TranscationNum spelling as well as TransactionNum)
        Dim AmountValue As Object = GetDialogueValue(Row, "Amount")
        Dim DateValue As Object = GetDialogueValue(Row, "Date")
        Dim TransactionNum As String = Convert.ToString(GetDialogueValue(Row, "TranscationNum", "TransactionNum", "TransactionID"))
        Dim Narrative As String = (Convert.ToString(GetDialogueValue(Row, "Comment1")) & " " &
                                   Convert.ToString(GetDialogueValue(Row, "Comment2"))).Trim()

        Dim TransAmount As String
        Dim DetailPercent As String
        Try
            TransAmount = ParseDecimalLenient(AmountValue).ToString(CultureInfo.InvariantCulture)
            DetailPercent = If(DetailRow("FORMULA") Is DBNull.Value, "0",
                               ParseDecimalLenient(DetailRow("FORMULA")).ToString(CultureInfo.InvariantCulture))
        Catch ex As FormatException
            ShowPaymentMessage("The payment amount could not be read: " & ex.Message)
            Exit Sub
        End Try

        Dim DatePaid As DateTime
        If Not TryParsePaymentDate(DateValue, DatePaid) Then
            ShowPaymentMessage("The payment date '" & Convert.ToString(DateValue) & "' could not be read.")
            Exit Sub
        End If

        Dim InsertSQL As String = ""
        InsertSQL = InsertSQL + vbCrLf + "INSERT INTO UNITSHUB_PAYMENTS "
        InsertSQL = InsertSQL + vbCrLf + "    (NODE_ID, CONTACT_ID, PLAN_ID, SEQ, DESCRIPTION, PERCENT, "
        InsertSQL = InsertSQL + vbCrLf + "     AMOUNT, DATEPAID, NARRATIVE, TRANSACTIONID, ACTIVE, DATECREATED, PAYMENT_ID) "
        InsertSQL = InsertSQL + vbCrLf + "SELECT "
        InsertSQL = InsertSQL + vbCrLf + "    '" & lblPID.Text.Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    '" & lblCID.Text.Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    '" & PaymentPlan.Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    '" & Convert.ToString(DetailRow("SEQ")).Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    '" & Convert.ToString(DetailRow("DESCRIPTION")).Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    " & DetailPercent & ", "
        InsertSQL = InsertSQL + vbCrLf + "    " & TransAmount & ", "
        ' Dates as real Oracle dates with an explicit format - a plain 'yyyy-MM-dd' string
        ' only converts if the session's NLS_DATE_FORMAT happens to match.
        InsertSQL = InsertSQL + vbCrLf + "    TO_DATE('" & DatePaid.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) & "', 'YYYY-MM-DD'), "
        InsertSQL = InsertSQL + vbCrLf + "    '" & Narrative.Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    '" & TransactionNum.Replace("'", "''") & "', "
        InsertSQL = InsertSQL + vbCrLf + "    'Y', TRUNC(SYSDATE), "
        ' PAYMENT_ID: next number after the highest existing one, as 7 digits (0000001, 0000002, ...).
        ' Worked out inside the same INSERT to keep the window for duplicates small; two saves at the
        ' exact same moment could still get the same number, so keep a UNIQUE constraint on PAYMENT_ID.
        ' Non-numeric PAYMENT_IDs (if any) are ignored.
        InsertSQL = InsertSQL + vbCrLf + "    LPAD(TO_CHAR(NVL(MAX(TO_NUMBER(PAYMENT_ID)), 0) + 1), 7, '0') "
        InsertSQL = InsertSQL + vbCrLf + "FROM UNITSHUB_PAYMENTS "
        InsertSQL = InsertSQL + vbCrLf + "WHERE REGEXP_LIKE(PAYMENT_ID, '^[0-9]+$') "

        ' Writes go through EBDB_CS, like every other INSERT/UPDATE in the project
        ' (MainPage uses DB.ExecuteNonQuery(EBDB_CS, ...)); EBDB is used for reads.
        Try
            DB.ExecuteNonQuery(EBDB_CS, InsertSQL)
        Catch ex As Exception
            ShowPaymentMessage("The payment could not be saved: " & ex.Message)
            Exit Sub
        End Try

        ' Confirm the row is really there (in case the helper swallows errors)
        Dim NewPaymentId As String = GetLinkedPaymentId(PaymentPlan, Convert.ToString(DetailRow("SEQ")))
        If String.IsNullOrEmpty(NewPaymentId) Then
            ShowPaymentMessage("The payment was not saved - no row was added to UNITSHUB_PAYMENTS.")
            Exit Sub
        End If

        ' A payment was linked during this visit - MainPage should write a history row
        ViewState("PaymentAssigned") = True

        ' Remember the PAYMENT_ID the INSERT just generated, for the Summary on Save
        Dim Nums As List(Of String) = TryCast(ViewState("LinkedPaymentNums"), List(Of String))
        If Nums Is Nothing Then Nums = New List(Of String)
        Nums.Add(NewPaymentId)
        ViewState("LinkedPaymentNums") = Nums

        BindPayments()
    End Sub

    ''' <summary>
    ''' Puts the row's PAYMENT_ID on its "Forget / Delete" link and adds a confirm prompt.
    ''' </summary>
    Protected Sub gvPayments_RowDataBound(sender As Object, e As GridViewRowEventArgs) Handles gvPayments.RowDataBound
        If e.Row.RowType <> DataControlRowType.DataRow Then Exit Sub

        Dim Lnk As LinkButton = TryCast(e.Row.FindControl("lnkForgetPayment"), LinkButton)
        If Lnk Is Nothing Then Exit Sub

        Dim PaymentId As String = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "PAYMENT_ID")).Trim()
        Dim Seq As String = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "SEQ")).Trim()

        Lnk.CommandArgument = PaymentId
        Lnk.OnClientClick = "return confirm('Delete payment Seq " & Seq.Replace("'", "") & " from this unit?');"
    End Sub

    ''' <summary>
    ''' "Forget / Delete": takes the payment off this unit by setting its
    ''' UNITSHUB_PAYMENTS row to ACTIVE = 'N' (every query on this form, LinkPayment's
    ''' next-SEQ logic and AutoTransfer's Paid Amount only use ACTIVE = 'Y' rows, so to
    ''' them it is gone; the row stays so history entries that name its PAYMENT_ID still
    ''' resolve). Limited to this unit + customer.
    ''' </summary>
    Protected Sub gvPayments_RowCommand(sender As Object, e As GridViewCommandEventArgs) Handles gvPayments.RowCommand
        If e.CommandName <> "ForgetPayment" Then Exit Sub
        lblPaymentMessage.Text = ""

        Dim PaymentId As String = Convert.ToString(e.CommandArgument).Trim()
        If PaymentId = "" Then Exit Sub

        Try
            DB.ExecuteNonQuery(EBDB_CS,
                "UPDATE UNITSHUB_PAYMENTS SET ACTIVE = 'N' " &
                "WHERE PAYMENT_ID = '" & PaymentId.Replace("'", "''") & "' " &
                "AND NODE_ID = '" & lblPID.Text.Trim().Replace("'", "''") & "' " &
                "AND CONTACT_ID = '" & lblCID.Text.Trim().Replace("'", "''") & "' " &
                "AND ACTIVE = 'Y'")
        Catch ex As Exception
            ShowPaymentMessage("The payment could not be deleted: " & ex.Message)
            Exit Sub
        End Try

        ' A payment linked and then deleted in the same visit cancels out; otherwise
        ' remember it for the history Summary on Save
        Dim Linked As List(Of String) = TryCast(ViewState("LinkedPaymentNums"), List(Of String))
        If Linked IsNot Nothing AndAlso Linked.Remove(PaymentId) Then
            ViewState("LinkedPaymentNums") = Linked
            ViewState("PaymentAssigned") = (Linked.Count > 0)
        Else
            Dim Forgotten As List(Of String) = TryCast(ViewState("ForgottenPaymentNums"), List(Of String))
            If Forgotten Is Nothing Then Forgotten = New List(Of String)
            If Not Forgotten.Contains(PaymentId) Then Forgotten.Add(PaymentId)
            ViewState("ForgottenPaymentNums") = Forgotten
        End If

        BindPayments()
    End Sub

    ''' <summary>Shows a message above the payments grid.</summary>
    Private Sub ShowPaymentMessage(Message As String)
        lblPaymentMessage.Text = Server.HtmlEncode(Message)
    End Sub

    ''' <summary>
    ''' Value of the first of the given keys found in the dialogue row (case-insensitive).
    ''' Returns Nothing if none of them exist.
    ''' </summary>
    Private Function GetDialogueValue(Row As Dictionary(Of String, Object), ParamArray Keys() As String) As Object
        For Each Key As String In Keys
            For Each Pair As KeyValuePair(Of String, Object) In Row
                If String.Equals(Pair.Key, Key, StringComparison.OrdinalIgnoreCase) Then Return Pair.Value
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Reads the payment date from the dialogue: a DateTime, or text in one of the
    ''' common formats (day first, as used in Bahrain).
    ''' </summary>
    Private Function TryParsePaymentDate(Value As Object, ByRef Result As DateTime) As Boolean
        If Value Is Nothing OrElse Value Is DBNull.Value Then Return False
        If TypeOf Value Is DateTime Then
            Result = CType(Value, DateTime)
            Return True
        End If

        Dim Text As String = Convert.ToString(Value).Trim()
        If Text.Length = 0 Then Return False

        Dim Formats() As String = {
            "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss",
            "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm:ss", "d/M/yyyy h:mm:ss tt",
            "dd-MM-yyyy", "dd-MMM-yyyy", "dd-MMM-yy", "dd.MM.yyyy", "yyyyMMdd"}

        If DateTime.TryParseExact(Text, Formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, Result) Then Return True
        Return DateTime.TryParse(Text, CultureInfo.GetCultureInfo("en-GB"), DateTimeStyles.AllowWhiteSpaces, Result)
    End Function

    ''' <summary>
    ''' The first UNITSHUB_PAYMENTPLANDETAILS line item under PlanId that this unit
    ''' (lblPID.Text) doesn't already have an ACTIVE UNITSHUB_PAYMENTS row for - i.e.
    ''' the next installment due. Returns an empty DataTable once every line item has
    ''' been linked.
    ''' </summary>
    Private Function GetNextPlanDetail(PlanId As String) As DataTable
        Dim SQL As String = ""
        SQL = SQL + vbCrLf + "SELECT SEQ, DESCRIPTION, FORMULA FROM ( "
        SQL = SQL + vbCrLf + "    SELECT D.DETAIL_ID AS SEQ, D.DESCRIPTION, D.FORMULA "
        SQL = SQL + vbCrLf + "    FROM UNITSHUB_PAYMENTPLANDETAILS D "
        SQL = SQL + vbCrLf + "    WHERE D.PLAN_ID = '" & PlanId.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "      AND NOT EXISTS ( "
        SQL = SQL + vbCrLf + "            SELECT 1 FROM UNITSHUB_PAYMENTS P "
        SQL = SQL + vbCrLf + "            WHERE P.NODE_ID = '" & lblPID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "              AND P.PLAN_ID = D.PLAN_ID "
        SQL = SQL + vbCrLf + "              AND P.SEQ = D.DETAIL_ID "
        SQL = SQL + vbCrLf + "              AND P.ACTIVE = 'Y' "
        SQL = SQL + vbCrLf + "          ) "
        SQL = SQL + vbCrLf + "    ORDER BY D.DETAIL_ID "
        SQL = SQL + vbCrLf + ") WHERE ROWNUM = 1 "

        Return GetDataTable(EBDB, SQL)
    End Function

    ''' <summary>
    ''' Best-effort numeric parse: strips anything that isn't a digit, a decimal
    ''' point, or a leading minus sign (a trailing '%', a currency symbol, thousands
    ''' separators, stray whitespace) before parsing. UNITSHUB_PAYMENTPLANDETAILS.
    ''' PERCENT is stored/displayed as e.g. "5%", which plain Convert.ToDecimal
    ''' rejects outright.
    ''' </summary>
    Private Function ParseDecimalLenient(value As Object) As Decimal
        If value Is Nothing OrElse value Is DBNull.Value Then
            Throw New FormatException("Expected a numeric value but got none (Nothing/DBNull).")
        End If

        If TypeOf value Is Decimal OrElse TypeOf value Is Double OrElse
       TypeOf value Is Integer OrElse TypeOf value Is Long Then
            Return Convert.ToDecimal(value, CultureInfo.InvariantCulture)
        End If

        Dim Raw As String = Convert.ToString(value).Trim()
        Dim Cleaned As New System.Text.StringBuilder()
        For Each Ch As Char In Raw
            If Char.IsDigit(Ch) OrElse Ch = "."c OrElse (Ch = "-"c AndAlso Cleaned.Length = 0) Then
                Cleaned.Append(Ch)
            End If
        Next

        Dim Result As Decimal
        If Not Decimal.TryParse(Cleaned.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, Result) Then
            Throw New FormatException("Could not parse '" & Raw & "' as a number.")
        End If
        Return Result
    End Function

    ''' <summary>Interprets the NEED_PAYMENT flag passed in the query string.
    ''' "1" (or "True"/"Y") means payment is needed; "0", empty or anything else means
    ''' no payment, so the panel stays hidden.</summary>
    Private Function IsPaymentNeeded(Value As String) As Boolean
        If String.IsNullOrWhiteSpace(Value) Then Return False
        Select Case Value.Trim().ToUpperInvariant()
            Case "1", "TRUE", "Y", "YES"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Private Function getPaymentPlan() As String
        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT NAV.VALUE_TEXT AS PAYMENTPLAN "
        SQL = SQL + vbCrLf + " FROM   UNITSHUB_NODES N "
        SQL = SQL + vbCrLf + " JOIN   UNITSHUB_ATTRIBUTES A "
        SQL = SQL + vbCrLf + "        ON A.PROJECT_ID     = N.PROJECT_ID "
        SQL = SQL + vbCrLf + "       AND A.NODE_TYPE_ID   = N.NODE_TYPE_ID "
        SQL = SQL + vbCrLf + "       And A.ATTRIBUTE_NAME = 'PAYMENTPLAN' "
        SQL = SQL + vbCrLf + " JOIN   UNITSHUB_NODE_ATTRIBUTE_VALUE NAV "
        SQL = SQL + vbCrLf + "        ON NAV.NODE_ID       = N.NODE_ID "
        SQL = SQL + vbCrLf + "       AND NAV.Display_order = A.Display_order "
        SQL = SQL + vbCrLf + " WHERE  N.NODE_ID = '" & lblPID.Text & "'"


        Return DB.RetreiveScalarSTRING(EBDB, SQL)


    End Function

    ''' <summary>Fills gvPayments for this unit's node/project/status/action. Does
    ''' nothing when the grid is hidden (Need Payment unticked for this action).</summary>
    Private Sub BindPayments()
        If Not pnlPayments.Visible Then Exit Sub
        gvPayments.DataSource = GetPayments()
        gvPayments.DataBind()
    End Sub

    ''' <summary>
    ''' UNITSHUB_PAYMENTS rows for this NODE_ID whose PLAN_ID/SEQ/DESCRIPTION match a
    ''' line in this action's payment plan (PLAN_ID from getPaymentPlan()) - the EXISTS
    ''' query combining UNITSHUB_PAYMENTPLANDETAILS / UNITSHUB_ACT_PAY_PLN_DETAILS.
    ''' </summary>
    Private Function GetPayments() As DataTable
        Dim PlanId As String = getPaymentPlan()

        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT P.* "
        SQL = SQL + vbCrLf + " FROM   UNITSHUB_PAYMENTS P "
        SQL = SQL + vbCrLf + " WHERE  P.ACTIVE = 'Y' "
        SQL = SQL + vbCrLf + "   AND  P.NODE_ID = '" & lblPID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "   AND  P.CONTACT_ID = '" & lblCID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "   AND  EXISTS ( "
        SQL = SQL + vbCrLf + "         SELECT 1 "
        SQL = SQL + vbCrLf + "         FROM   UNITSHUB_PAYMENTPLANDETAILS D "
        SQL = SQL + vbCrLf + "         LEFT JOIN UNITSHUB_ACT_PAY_PLN_DETAILS L "
        SQL = SQL + vbCrLf + "                ON L.PLAN_ID    = D.PLAN_ID "
        SQL = SQL + vbCrLf + "               AND L.DETAIL_ID  = D.DETAIL_ID "
        SQL = SQL + vbCrLf + "               AND L.PROJECT_ID = '" & lblPRJID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "               AND L.STATUS_ID  = '" & lblSTATEID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "               AND L.ACTION_ID  = '" & lblActionID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "         WHERE  D.PLAN_ID     = '" & PlanId.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "           AND  D.PLAN_ID     = P.PLAN_ID "
        SQL = SQL + vbCrLf + "           AND  D.DETAIL_ID   = P.SEQ "
        SQL = SQL + vbCrLf + "           AND  D.DESCRIPTION = P.DESCRIPTION "
        SQL = SQL + vbCrLf + "       ) "
        SQL = SQL + vbCrLf + " ORDER BY P.SEQ "

        Return GetDataTable(EBDB, SQL)
    End Function
    ''' <summary>
    ''' Looks for this unit (lblPID.Text) in UNITSHUB_CUSTOMERPROPERTIES. If a row is
    ''' found, its CONTACT_ID becomes lblCID.Text (the name and CPR boxes are NOT
    ''' filled in), and UNIT_ACCOUNT / COMMENTS from that same
    ''' UNITSHUB_CUSTOMERPROPERTIES row populate txtAccount / txtComments. If the unit
    ''' has more than one customer row, the most recently created one (highest
    ''' CREATED_AT) is used.
    ''' Returns True when a customer was loaded.
    ''' </summary>
    Private Function LoadCustomerFromProperties() As Boolean
        If String.IsNullOrWhiteSpace(lblPID.Text) Then Return False

        Dim SQL As String = ""
        SQL = SQL + vbCrLf + " SELECT CONTACT_ID, UNIT_ACCOUNT, COMMENTS FROM ( "
        SQL = SQL + vbCrLf + "     SELECT CONTACT_ID, UNIT_ACCOUNT, COMMENTS "
        SQL = SQL + vbCrLf + "     FROM   UNITSHUB_CUSTOMERPROPERTIES "
        SQL = SQL + vbCrLf + "     WHERE  NODE_ID = '" & lblPID.Text.Replace("'", "''") & "' "
        SQL = SQL + vbCrLf + "       AND  CONTACT_ID IS NOT NULL "
        SQL = SQL + vbCrLf + "     ORDER BY CREATED_AT DESC "
        SQL = SQL + vbCrLf + " ) WHERE ROWNUM = 1 "

        Dim PropertiesDT As DataTable = GetDataTable(EBDB, SQL)
        If PropertiesDT Is Nothing OrElse PropertiesDT.Rows.Count = 0 Then Return False

        Dim ContactId As String = Convert.ToString(PropertiesDT.Rows(0)("CONTACT_ID")).Trim()
        If String.IsNullOrEmpty(ContactId) Then Return False

        lblCID.Text = ContactId
        txtAccount.Text = Convert.ToString(PropertiesDT.Rows(0)("UNIT_ACCOUNT"))
        txtComments.Text = Convert.ToString(PropertiesDT.Rows(0)("COMMENTS"))

        ' Customer name / CPR are deliberately NOT loaded when the form opens:
        ' txtCustomerName / txtCustomerCPR stay empty until a customer is picked
        ' with "Customer / CPR:" or "Add New Customer".

        Return True
    End Function

    Protected Sub imgClose_Click(sender As Object, e As ImageClickEventArgs) Handles imgClose.Click
        VendorPopupHelper.RegisterPopupSelectionAndClose(Me, False, skipPostBack:=False)
    End Sub
    Protected Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        VendorPopupHelper.RegisterPopupSelectionAndClose(Me, False, skipPostBack:=False)
    End Sub

    Private Sub lnkLinkAccount_Click(sender As Object, e As EventArgs) Handles lnkLinkAccount.Click
        Dim SelectedAccount As List(Of Dictionary(Of String, Object)) =
TryCast(VendorPopupHelper.GetPopupReturnValue(Me, "SelectedAccount"),
        List(Of Dictionary(Of String, Object)))

        If SelectedAccount Is Nothing OrElse SelectedAccount.Count = 0 Then Exit Sub

        Dim row As Dictionary(Of String, Object) = SelectedAccount(0)

        txtAccount.Text = Convert.ToString(row("ID"))

        UpdateControlsEnabledState()
        BindPayments()
    End Sub
End Class