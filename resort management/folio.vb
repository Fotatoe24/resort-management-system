Imports System.Data
Imports System.Data.OleDb

Imports CrystalDecisions.CrystalReports.Engine
Imports CrystalDecisions.Shared
Imports System.IO

Public Class folio

    Public Property SelectedBookingID As String
    Private isLoading As Boolean = False
    Private currentBalance As Decimal = 0D

    Private Sub folio_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Not String.IsNullOrEmpty(SelectedBookingID) Then
            lblBkID.Text = SelectedBookingID
            LoadFolioDetails(SelectedBookingID)
            roundcorners()
        End If
    End Sub
    Sub roundcorners()
        Dim raduis As Integer = 20
        SetRoundedCorners(Panel1, raduis)
        SetRoundedCorners(Panel2, raduis)
        SetRoundedCorners(Panel3, raduis)
        SetRoundedCorners(Panel4, raduis)
        SetRoundedCorners(Panel5, raduis)
        SetRoundedCorners(Panel6, raduis)
        SetRoundedCorners(Panel7, raduis)
        SetRoundedCorners(Panel8, raduis)
    End Sub

    Sub LoadFolioDetails(bookingID As String)

        opendb()
        isLoading = True

        If db.State = ConnectionState.Closed Then db.Open()

        Dim sqlInfo As String =
    "SELECT g.guestName, r.roomNumber, r.roomName, r.Price, " &
    "b.[check-in], b.[check-out], " &
    "b.amountPaid, b.status, b.[drivers room], b.[extra mattress] " &
    "FROM (Bookings b " &
    "LEFT JOIN guests g ON b.guestID = g.guestID) " &
    "LEFT JOIN Rooms r ON IIf(b.RoomID = '' OR b.RoomID IS NULL, b.roomUsed, b.RoomID) = r.RoomID " &
    "WHERE b.bookingID = '" & bookingID & "'"

        Dim dtInfo As New DataTable
        Dim daInfo As New OleDb.OleDbDataAdapter(sqlInfo, db)
        daInfo.Fill(dtInfo)

        If dtInfo.Rows.Count = 0 Then
            MsgBox("Booking not found.", MsgBoxStyle.Critical)
            Me.Close()
            Exit Sub
        End If

        Dim row As DataRow = dtInfo.Rows(0)

        Dim checkInDate As Date = CDate(row("check-in"))
        Dim actualCheckout As Date = CDate(row("check-out")) ' ✅ ONLY DATABASE VALUE

        Dim driversQty As Integer = If(IsDBNull(row("drivers room")), 0, CInt(row("drivers room")))
        Dim mattressQty As Integer = If(IsDBNull(row("extra mattress")), 0, CInt(row("extra mattress")))

        ' ── ORDERS ─────────────────────────────
        Dim sqlOrders As String =
            "SELECT Description, Quantity, [Unit Price], Total
             FROM guest_orders
             WHERE bookingID = '" & bookingID & "'"

        Dim dtOrders As New DataTable
        Dim daOrders As New OleDb.OleDbDataAdapter(sqlOrders, db)
        daOrders.Fill(dtOrders)

        ListView1.Items.Clear()
        ListView1.View = View.Details

        Dim driverPrice As Decimal = GetAmenityPrice("drivers Room")
        Dim mattressPrice As Decimal = GetAmenityPrice("extra mattress")

        ' ── NIGHTS CALCULATION (SAFE) ──
        Dim nights As Integer = CInt((actualCheckout.Date - checkInDate.Date).Days)
        If nights <= 0 Then nights = 1

        Dim pricePerNight As Decimal = CDec(row("Price"))
        Dim roomTotal As Decimal = nights * pricePerNight

        ' ── ROOM ROW ──
        Dim roomItem As New ListViewItem("Room charge")
        roomItem.SubItems.Add(nights & " night/s")
        roomItem.SubItems.Add("₱" & FormatNumber(pricePerNight, 2))
        roomItem.SubItems.Add("₱" & FormatNumber(roomTotal, 2))
        ListView1.Items.Add(roomItem)

        ' ── DRIVER CHARGE ──
        Dim totalDrivers As Decimal = driversQty * driverPrice * nights

        If driversQty > 0 Then
            Dim lvi As New ListViewItem("Drivers Room")
            lvi.SubItems.Add(driversQty & " x (" & nights & " night/s)")
            lvi.SubItems.Add("₱" & FormatNumber(driverPrice, 2))
            lvi.SubItems.Add("₱" & FormatNumber(totalDrivers, 2))
            ListView1.Items.Add(lvi)
        End If

        ' ── MATTRESS CHARGE ──
        Dim totalMattress As Decimal = mattressQty * mattressPrice * nights

        If mattressQty > 0 Then
            Dim lvi As New ListViewItem("Extra Mattress")
            lvi.SubItems.Add(mattressQty & " x (" & nights & " night/s)")
            lvi.SubItems.Add("₱" & FormatNumber(mattressPrice, 2))
            lvi.SubItems.Add("₱" & FormatNumber(totalMattress, 2))
            ListView1.Items.Add(lvi)
        End If

        ' ── FOOD ORDERS ──
        Dim foodTotal As Decimal = 0

        For Each oRow As DataRow In dtOrders.Rows
            Dim lvi As New ListViewItem(oRow("Description").ToString)
            lvi.SubItems.Add(oRow("Quantity").ToString)
            lvi.SubItems.Add("₱" & FormatNumber(oRow("Unit Price"), 2))
            lvi.SubItems.Add("₱" & FormatNumber(oRow("Total"), 2))
            ListView1.Items.Add(lvi)

            foodTotal += If(IsDBNull(oRow("Total")), 0D, Convert.ToDecimal(oRow("Total")))
        Next

        ' ── TOTALS ──
        Dim grandTotal As Decimal = roomTotal + foodTotal + totalDrivers + totalMattress
        Dim amountpaid As Decimal = If(IsDBNull(row("amountPaid")) OrElse row("amountPaid").ToString().Trim() = "", "N/A", row("amountPaid").ToString())
        Dim balance As Decimal = grandTotal - amountpaid
        currentBalance = balance

        ' ── LABELS ──
        lblGuestName.Text = row("guestName").ToString
        lblRoom.Text = row("roomNumber") & " - " & row("roomName")
        lblCheckIn.Text = FormatDateTime(row("check-in"), DateFormat.ShortDate)
        lblCheckOut.Text = FormatDateTime(actualCheckout, DateFormat.ShortDate)

        lblGrandTotal.Text = "₱" & FormatNumber(grandTotal, 2)
        lblAmountPaid.Text = "₱" & FormatNumber(amountpaid, 2)

        ' ── BALANCE LOGIC (DYNAMIC) ──
        If balance > 0 Then
            lblDiplay.Text = "Balance Due"
            lblBalance.Text = "₱ " & FormatNumber(balance, 2)
            lblBalance.ForeColor = Color.DarkRed

        ElseIf balance = 0 Then
            lblDiplay.Text = "Settled"
            lblBalance.Text = "₱ 0.00"
            lblBalance.ForeColor = Color.Green

        Else
            lblDiplay.Text = "Refund"
            lblBalance.Text = "₱ " & FormatNumber(Math.Abs(balance), 2)
            lblBalance.ForeColor = Color.Blue
        End If

        ' ── STATUS ──
        lblStatus.Text = row("status").ToString.ToUpper

        Select Case lblStatus.Text
            Case "OCCUPIED" : lblStatus.BackColor = Color.LightSkyBlue
            Case "CHECKING OUT" : lblStatus.BackColor = Color.Orange
            Case "CHECKED-OUT" : lblStatus.BackColor = Color.LightGray
            Case "PENDING" : lblStatus.BackColor = Color.Red
        End Select

        If lblStatus.Text = "CHECKED-OUT" Then
            btnAddPayment.Enabled = False
            btnCheckOut.Enabled = False
        End If


        isLoading = False
    End Sub

    ' ── ADD PAYMENT ──
    Private Sub btnAddPayment_Click(sender As Object, e As EventArgs) Handles btnAddPayment.Click

        If db.State = ConnectionState.Closed Then db.Open()

        Dim input As String = InputBox("Enter payment amount:", "Add Payment")
        If input = "" Then Exit Sub

        Dim payment As Decimal
        If Not Decimal.TryParse(input, payment) OrElse payment <= 0 Then
            MsgBox("Invalid amount.")
            Exit Sub
        End If

        Dim sql As String =
            "UPDATE Bookings SET amountPaid = amountPaid + " & payment &
            " WHERE bookingID = '" & SelectedBookingID & "'"

        Dim cmd As New OleDbCommand(sql, db)
        cmd.ExecuteNonQuery()

        MsgBox("Payment added: ₱" & FormatNumber(payment, 2))
        LoadFolioDetails(SelectedBookingID)
    End Sub

    Private Sub btnCheckOut_Click(sender As Object, e As EventArgs) Handles btnCheckOut.Click

        If db.State = ConnectionState.Closed Then db.Open()

        ' ── Get original checkout date ──
        Dim sqlDate As String =
        "SELECT [check-out] FROM Bookings WHERE bookingID = '" & SelectedBookingID & "'"

        Dim cmdDate As New OleDbCommand(sqlDate, db)
        Dim originalCheckout As Date = CDate(cmdDate.ExecuteScalar())

        Dim today As Date = Date.Today

        If currentBalance > 0D Then
            MsgBox("Cannot checkout. Balance still due.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        ' ── CASE 1: ON TIME CHECKOUT ──
        If today = originalCheckout Then

            If MsgBox("Proceed with checkout?", MsgBoxStyle.YesNo + MsgBoxStyle.Question) = MsgBoxResult.No Then
                Exit Sub
            End If

            FinalizeCheckout(originalCheckout, "CHECKED-OUT")
            Exit Sub
        End If

        ' ── CASE 2: EARLY CHECKOUT ──
        If today < originalCheckout Then

            If MsgBox(
            "EARLY CHECKOUT DETECTED" & vbCrLf & vbCrLf &
            "Planned checkout: " & originalCheckout.ToShortDateString() & vbCrLf &
            "Today: " & today.ToShortDateString() & vbCrLf & vbCrLf &
            "Proceed and request manager validation?",
            MsgBoxStyle.YesNo + MsgBoxStyle.Question,
            "Early Checkout"
        ) = MsgBoxResult.No Then
                Exit Sub
            End If

            ' ➜ DO NOT checkout yet
            ' ➜ Mark for manager validation
            Dim todayStr As String = today.ToString("dd/MM/yyyy")
            Dim parsedToday As Date = Date.ParseExact(todayStr, "dd/MM/yyyy", Nothing)

            Dim sql As String =
            "UPDATE Bookings SET " &
            "[check-out]=#" & parsedToday.ToString("yyyy-MM-dd HH:mm:ss") & "#, " &
            "status='PENDING' " &
            "WHERE bookingID='" & SelectedBookingID & "'"

            Dim cmd As New OleDbCommand(sql, db)
            cmd.ExecuteNonQuery()

            MsgBox("Early checkout submitted for manager approval.", MsgBoxStyle.Information)

            Me.Close()
            Exit Sub
        End If

        ' ── CASE 3: LATE CHECKOUT (optional) ──
        If today > originalCheckout Then

            If MsgBox("Guest is past checkout date. Proceed?", MsgBoxStyle.YesNo) = MsgBoxResult.No Then
                Exit Sub
            End If

            FinalizeCheckout(today, "CHECKED-OUT")
        End If


    End Sub

    Private Sub folio_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        If e.KeyCode = Keys.Escape Then Me.Close()
    End Sub

    Private Sub FinalizeCheckout(actualCheckout As Date, newStatus As String)

        ' Step 1: Get RoomID before clearing it
        Dim getRoomSql As String = "SELECT RoomID FROM Bookings WHERE bookingID='" & SelectedBookingID & "'"
        Dim getRoomCmd As New OleDbCommand(getRoomSql, db)
        Dim savedRoomID As String = getRoomCmd.ExecuteScalar().ToString()

        Dim checkoutStr As String = actualCheckout.ToString("dd/MM/yyyy")
        Dim parsedCheckout As Date = Date.ParseExact(checkoutStr, "dd/MM/yyyy", Nothing)

        Dim sql As String =
        "UPDATE Bookings SET status='" & newStatus & "', " &
        "[check-out]=#" & parsedCheckout.ToString("yyyy-MM-dd HH:mm:ss") & "# " &
        "WHERE bookingID='" & SelectedBookingID & "'"

        Dim cmd As New OleDbCommand(sql, db)
        cmd.ExecuteNonQuery()

        ' Step 3: Close and reopen connection
        ' Step 3: Close and reopen connection
        If db.State = ConnectionState.Open Then db.Close()
        If db.State = ConnectionState.Closed Then db.Open()

        ' Force Crystal to re-read from DB
        crystal_form.crptView.ReportSource = Nothing
        crystal_form.crptView.Refresh()

        MsgBox("Checkout saved as " & newStatus & ".", MsgBoxStyle.Information)

        ' Step 4: Load and show report BEFORE clearing RoomID
        LoadReport(SelectedBookingID)
        crystal_form.ShowDialog()

        ' Step 5: NOW clear the RoomID after report is done
        Dim clearSql As String =
        "UPDATE Bookings SET RoomID='', roomUsed='" & savedRoomID & "' " &
        "WHERE bookingID='" & SelectedBookingID & "'"

        Dim clearCmd As New OleDbCommand(clearSql, db)
        clearCmd.ExecuteNonQuery()

        Me.Close()

    End Sub

    Private Sub SetDatabaseLogon(report As ReportDocument, server As String, database As String, userId As String, password As String)
        Dim logonInfo As New TableLogOnInfo()
        Dim connectionInfo As New ConnectionInfo()

        ' Set the new connection details
        connectionInfo.ServerName = server
        connectionInfo.DatabaseName = database
        connectionInfo.UserID = userId
        connectionInfo.Password = password

        ' Loop through each table in the report and apply the connection info
        For Each table As Table In report.Database.Tables
            logonInfo = table.LogOnInfo
            logonInfo.ConnectionInfo = connectionInfo
            table.ApplyLogOnInfo(logonInfo)

            ' Check table connectivity
            If Not table.TestConnectivity() Then
                MessageBox.Show("Test connectivity failed for table: " & table.Name)
                table.Location = database & ".dbo." & table.Location.Substring(table.Location.LastIndexOf(".") + 1)
            End If
        Next

        ' Apply connection info to subreports if any
        For Each subreport As ReportDocument In report.Subreports
            For Each table As Table In subreport.Database.Tables
                logonInfo = table.LogOnInfo
                logonInfo.ConnectionInfo = connectionInfo
                table.ApplyLogOnInfo(logonInfo)
            Next
        Next
    End Sub

    Private Sub LoadReport(selectedBookingID As String)

        Try
            Dim crystal As New ReportDocument()

            crystal.Load(Application.StartupPath & "\rptBookingReceipt.rpt")

            Dim server As String = ""
            Dim database As String = Application.StartupPath & "\database\resortDb.mdb"
            Dim userId As String = ""
            Dim password As String = ""

            SetDatabaseLogon(crystal, server, database, userId, password)

            ' ⭐ FILTER TO ONLY 1 BOOKING


            ' ⭐ FORCE REFRESH (IMPORTANT FOR DISPLAY)
            crystal.Refresh()
            crystal_form.crptView.ReportSource = Nothing
            crystal_form.crptView.Refresh()
            crystal.SetParameterValue("bookingID", selectedBookingID)
            crystal_form.crptView.ReportSource = crystal
            crystal_form.crptView.Zoom(75)

        Catch ex As Exception
            MessageBox.Show("Error loading report: " & ex.Message)
        End Try

    End Sub

    Private Sub btnPrintBill_Click(sender As Object, e As EventArgs) Handles btnPrintBill.Click
        If String.IsNullOrEmpty(SelectedBookingID) Then
            MsgBox("No booking selected.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        LoadReport(SelectedBookingID)
        crystal_form.ShowDialog()
    End Sub
End Class