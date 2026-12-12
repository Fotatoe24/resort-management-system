Imports System.Data
Imports System.Data.OleDb

Public Class during_stay

    Public BookingID As String
    Public RoomID As String
    Public guestID As String
    Public dtCheckOut As Date
    Public dtCheckin As Date
    Public Roomprice As Integer
    Public amountpaid As Decimal
    Private originalCheckoutDate As Date
    Private isLoading As Boolean = False
    Private isEarlyCheckout As Boolean = False

    Private Sub during_stay_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        opendb_booking()
        opendb_guests()
        opendb_ammenities()
        opendb()
        Me.KeyPreview = True   ' <-- important
        Me.Focus()
        loadBookinData()
        LoadAvailableRooms()
        roundcorners()
    End Sub

    Sub roundcorners()
        SetRoundedCorners(Panel3, 50)
    End Sub
    Private Sub during_stay_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        If e.KeyCode = Keys.Escape Then
            If MsgBox("Exit?", MsgBoxStyle.YesNo) = MsgBoxResult.Yes Then
                ' Me.Close()
            End If
        End If
    End Sub


    Private Sub loadBookinData()
        Try
            If db4.State = ConnectionState.Closed Then db4.Open()
            tblbooking = New OleDb.OleDbDataAdapter("SELECT * FROM Bookings WHERE [bookingID ] Like '%" & BookingID & "%'", db4)
            dbds4 = New DataSet
            tblbooking.Fill(dbds4, "Bookings")

            If dbds4.Tables("Bookings").Rows.Count > 0 Then

                Dim row As DataRow = dbds4.Tables("Bookings").Rows(0)
                guestID = If(IsDBNull(row("guestID")) OrElse row("guestID").ToString().Trim() = "", "N/A", row("guestID").ToString())
                nudDriversRoom.Value = If(IsDBNull(row("drivers room")) OrElse row("drivers room").ToString().Trim() = "", "N/A", row("drivers room").ToString())
                nudExtraMat.Value = If(IsDBNull(row("extra mattress")) OrElse row("extra mattress").ToString().Trim() = "", "N/A", row("extra mattress").ToString())
                DateTimePicker1.Value = If(IsDBNull(row("check-out")) OrElse row("check-out").ToString().Trim() = "", "N/A", row("check-out").ToString())
                dtCheckOut = If(IsDBNull(row("check-out")) OrElse row("check-out").ToString().Trim() = "", "N/A", row("check-out").ToString())
                dtCheckin = If(IsDBNull(row("check-in")) OrElse row("check-in").ToString().Trim() = "", "N/A", row("check-in").ToString())
                amountpaid = If(IsDBNull(row("amountPaid")) OrElse row("amountPaid").ToString().Trim() = "", "N/A", row("amountPaid").ToString())
                originalCheckoutDate = CDate(row("check-out"))
                DateTimePicker1.Value = originalCheckoutDate
            End If

            If db5.State = ConnectionState.Closed Then db5.Open()
            tblguests = New OleDb.OleDbDataAdapter("SELECT * FROM Guests WHERE [guestID ] Like '%" & guestID & "%'", db5)
            dbds5 = New DataSet
            tblguests.Fill(dbds5, "Guests")

            If dbds5.Tables("Guests").Rows.Count > 0 Then

                Dim row As DataRow = dbds5.Tables("Guests").Rows(0)

                txtGname.Text = If(IsDBNull(row("guestName")) OrElse row("guestName").ToString().Trim() = "", "N/A", row("guestName").ToString())
                txtGcontact.Text = If(IsDBNull(row("guestContact")) OrElse row("guestContact").ToString().Trim() = "", "N/A", row("guestContact").ToString())
                txtGaddress.Text = If(IsDBNull(row("guestAddress")) OrElse row("guestAddress").ToString().Trim() = "", "N/A", row("guestAddress").ToString())
            End If


            If db.State = ConnectionState.Closed Then db.Open()
            Rooms = New OleDb.OleDbDataAdapter("SELECT * FROM Rooms WHERE [RoomID ] Like '%" & RoomID & "%'", db)
            dbds = New DataSet
            Rooms.Fill(dbds, "Rooms")

            If dbds.Tables("Rooms").Rows.Count > 0 Then
                Dim row As DataRow = dbds.Tables("Rooms").Rows(0)

                lblRoomNo.Text = If(IsDBNull(row("roomNumber")) OrElse row("roomNumber").ToString().Trim() = "", "N/A", row("roomNumber").ToString())
                lblRoomType.Text = If(IsDBNull(row("Type")) OrElse row("Type").ToString().Trim() = "", "N/A", row("Type").ToString())
                lblRoomClass.Text = If(IsDBNull(row("Classification")) OrElse row("Classification").ToString().Trim() = "", "N/A", row("Classification").ToString())
                Roomprice = If(IsDBNull(row("Price")) OrElse row("Price").ToString().Trim() = "", "N/A", row("Price").ToString())
                lblPrice.Text = "₱ " & Roomprice
            End If

            lblAmountpd.Text = "₱ " & amountpaid.ToString("N2")

            lblaccom.Text = "₱ " & calculateStayPrice().ToString("N2")

            LoadGuestOrders(BookingID)

            lbltotal.Text = "₱ " & calculateGrandTotal().ToString("N2")

            'lblbalance.Text = "₱ " & calculatebalance().ToString("N2")
            RefreshTotals()

        Catch ex As Exception

        End Try
    End Sub

    Private Sub unlockfields()
        btnsave.Enabled = True
        btnedit.Enabled = False
        btncheckout.Enabled = False

        txtGname.Enabled = True
        txtGcontact.Enabled = True
        txtGaddress.Enabled = True

        '  DateTimePicker1.Enabled = True

        nudExtraMat.Enabled = True
        nudDriversRoom.Enabled = True
    End Sub

    Private Sub lockfields()
        btnsave.Enabled = False
        btnedit.Enabled = True
        btncheckout.Enabled = True

        txtGname.Enabled = False
        txtGcontact.Enabled = False
        txtGaddress.Enabled = False

        '   DateTimePicker1.Enabled = False

        nudExtraMat.Enabled = False
        nudDriversRoom.Enabled = False
    End Sub

    Private Sub btnedit_Click(sender As Object, e As EventArgs) Handles btnedit.Click

        unlockfields()
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        lockfields()

        If isEarlyCheckout Then
            If MsgBox(
                    "EARLY CHECK-OUT DETECTED" & vbCrLf & vbCrLf &
                    "Original check-out: " & originalCheckoutDate.ToShortDateString() & vbCrLf &
                    "New check-out: " & DateTimePicker1.Value.ToShortDateString() & vbCrLf &
                    "Proceed?",
                    MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Early Checkout..."
                ) = MsgBoxResult.No Then
                Exit Sub
            End If
        End If

        If MsgBox("Do you want to save the changes you made to its database?", MsgBoxStyle.DefaultButton1 + vbYesNo, "updating...") = MsgBoxResult.Yes Then
            If db5.State = ConnectionState.Closed Then db5.Open()
            dbcmd = New OleDb.OleDbCommand("UPDATE Guests SET [guestName]= '" & txtGname.Text.Trim & "',[guestContact]= '" & txtGcontact.Text.Trim & "',[guestAddress]= '" & txtGaddress.Text.Trim & "' WHERE [guestID]Like '" & guestID & "'", db5)
            dbcmd.ExecuteNonQuery()

            If db4.State = ConnectionState.Closed Then db4.Open()
            dbcmd = New OleDb.OleDbCommand("UPDATE Bookings SET [check-out]= '" & DateTimePicker1.Value & "',[drivers room]= '" & nudDriversRoom.Value & "',[extra mattress]= '" & nudExtraMat.Value & "' ,[amountPaid]= '" & lblAmountpd.Text.Trim & "' ,[TotalAmount]= '" & lblaccom.Text.Trim & "' ,[balance]= '" & lblbalance.Text.Trim & "'  WHERE [bookingID] Like '" & BookingID & "'", db4)
            dbcmd.ExecuteNonQuery()

            UpdateBookingTotals()
            RecalculateBookingBalance(BookingID)

            loadBookinData()
            lockfields()
        Else
            loadBookinData()
            lockfields()
        End If

    End Sub

    Private Sub btncheckout_Click(sender As Object, e As EventArgs) Handles btncheckout.Click
        If MsgBox("Are you sure you want to check out this guest?", MsgBoxStyle.YesNo, "Cheking out") = MsgBoxResult.Yes Then
            Dim f As New folio
            f.SelectedBookingID = BookingID

            If f.ShowDialog() = DialogResult.OK Then
                Me.Close()
            End If
        End If
    End Sub

    Private Function calculateStayPrice() As Decimal

        Dim bdnights As Integer = Math.Max(1, CInt((DateTimePicker1.Value.Date - dtCheckin.Date).TotalDays))
        If bdnights < 0 Then bdnights = 0

        Dim totalroomprice As Decimal = Roomprice * bdnights

        Dim driversPrice As Decimal = GetAmenityPrice("drivers Room") * nudDriversRoom.Value * bdnights
        Dim extrasmatPrice As Decimal = GetAmenityPrice("extra mattress") * nudExtraMat.Value * bdnights

        Return totalroomprice + driversPrice + extrasmatPrice

    End Function

    Private Function calculatebalance() As Decimal

        Dim grandTotal As Decimal = calculateGrandTotal()

        Return grandTotal - amountpaid

    End Function


    Private Function calculateGrandTotal() As Decimal

        Dim stayTotal As Decimal = calculateStayPrice()
        Dim ordersTotal As Decimal = GetOrdersTotal()

        Return stayTotal + ordersTotal

    End Function

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs) Handles DateTimePicker1.ValueChanged
        If isLoading Then Exit Sub

        RefreshTotals()
    End Sub

    Private Sub nudDriversRoom_ValueChanged(sender As Object, e As EventArgs) Handles nudDriversRoom.ValueChanged
        If isLoading Then Exit Sub
        RefreshTotals()
    End Sub

    Private Sub nudExtraMat_ValueChanged(sender As Object, e As EventArgs) Handles nudExtraMat.ValueChanged
        If isLoading Then Exit Sub
        RefreshTotals()
    End Sub

    Sub LoadGuestOrders(ByVal bookingID As String)

        Try
            If db.State = ConnectionState.Closed Then
                db.Open()
            End If

            Dim sql As String = "SELECT * FROM guest_orders WHERE bookingID = ?"

            Dim cmd As New OleDb.OleDbCommand(sql, db)
            cmd.Parameters.AddWithValue("?", bookingID)

            tblorders = New OleDb.OleDbDataAdapter(cmd)
            dbds7 = New DataSet()
            tblorders.Fill(dbds7, "guest_orders")

            If dbds7.Tables("guest_orders").Rows.Count > 0 Then
                dvgOrders.DataSource = dbds7.Tables("guest_orders")
                dvgOrders.Columns("Stock ID").Visible = False
                dvgOrders.Columns("bookingID").Visible = False
                dvgOrders.Columns("Cashier Name").Visible = False
            Else
                dvgOrders.DataSource = Nothing
            End If

            lblOrdersTotal.Text = "₱ " & GetOrdersTotal().ToString("N2")
        Catch ex As Exception
            MessageBox.Show("Error loading guest orders: " & ex.Message)
        Finally
            If db.State = ConnectionState.Open Then db.Close()
        End Try

    End Sub

    Private Function GetOrdersTotal() As Decimal

        Dim total As Decimal = 0

        Try
            If dbds7 IsNot Nothing AndAlso dbds7.Tables.Contains("guest_orders") Then
                For Each row As DataRow In dbds7.Tables("guest_orders").Rows
                    If Not IsDBNull(row("Total")) Then
                        total += Convert.ToDecimal(row("Total"))
                    End If
                Next
            End If
        Catch ex As Exception
            MessageBox.Show("Error computing orders total: " & ex.Message)
        End Try

        Return total

    End Function
    Private Sub RefreshTotals()

        Dim selectedCheckout As Date = DateTimePicker1.Value.Date

        isEarlyCheckout = selectedCheckout < originalCheckoutDate

        lblaccom.Text = "₱ " & calculateStayPrice().ToString("N2")
        lbltotal.Text = "₱ " & calculateGrandTotal().ToString("N2")
        ' lblbalance.Text = "₱ " & calculatebalance().ToString("N2")

        Dim balance As Decimal = calculatebalance()

        ' ── Dynamic balance logic ──
        If balance > 0 Then
            lblbalance.Text = "₱ " & FormatNumber(balance, 2)
            lblbalance.ForeColor = Color.DarkRed
            lblBalanceStatus.Text = "BALANCE"

        ElseIf balance = 0 Then
            lblbalance.Text = "₱ 0.00"
            lblbalance.ForeColor = Color.Green
            lblBalanceStatus.Text = "SETTLED"

        Else
            Dim refund As Decimal = Math.Abs(balance)
            lblbalance.Text = "₱ " & FormatNumber(refund, 2)
            lblbalance.ForeColor = Color.Blue
            lblBalanceStatus.Text = "REFUND"
        End If
    End Sub

    Private Sub btnaExtendStay_Click(sender As Object, e As EventArgs) Handles btnaExtendStay.Click
        If MsgBox("Are you sure you want to extend the stay for this guest?", MsgBoxStyle.YesNo) = MsgBoxResult.Yes Then
            DateTimePicker1.Enabled = True
            btnsave.Enabled = True
        Else
            DateTimePicker1.Enabled = False
            btnsave.Enabled = False
        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        DateTimePicker1.Enabled = False
        lockfields()
    End Sub

    Private Sub UpdateBookingTotals()

        If db4.State = ConnectionState.Closed Then db4.Open()

        Dim stayTotal As Decimal = calculateStayPrice()
        Dim grandTotal As Decimal = calculateGrandTotal()
        Dim balance As Decimal = calculatebalance()

        Dim sql As String = "UPDATE Bookings SET TotalAmount = ?, balance = ? WHERE bookingID = ?"

        Dim cmd As New OleDbCommand(sql, db4)
        cmd.Parameters.AddWithValue("?", grandTotal)
        cmd.Parameters.AddWithValue("?", balance)
        cmd.Parameters.AddWithValue("?", BookingID)

        cmd.ExecuteNonQuery()

    End Sub

    Sub TransferRoom(bookingID As String)

        If cboRooms.SelectedIndex = -1 Then
            MsgBox("Please select a room.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim newRoomID As String = cboRooms.SelectedValue.ToString()

        If db.State = ConnectionState.Closed Then db.Open()

        ' 1. Get current room
        Dim oldRoomID As String = ""
        Dim cmdGet As New OleDb.OleDbCommand("SELECT RoomID FROM Bookings WHERE bookingID = ?", db)
        cmdGet.Parameters.AddWithValue("?", bookingID)

        Dim result = cmdGet.ExecuteScalar()
        If result IsNot Nothing Then oldRoomID = result.ToString()

        ' 2. Update booking to new room
        Dim cmdUpdateBooking As New OleDb.OleDbCommand(
        "UPDATE Bookings SET RoomID = ? WHERE bookingID = ?", db)

        cmdUpdateBooking.Parameters.AddWithValue("?", newRoomID)
        cmdUpdateBooking.Parameters.AddWithValue("?", bookingID)
        cmdUpdateBooking.ExecuteNonQuery()

        ' 3. Set old room AVAILABLE
        Dim cmdOldRoom As New OleDb.OleDbCommand(
        "UPDATE Rooms SET Status = 'AVAILABLE' WHERE RoomID = ?", db)

        cmdOldRoom.Parameters.AddWithValue("?", oldRoomID)
        cmdOldRoom.ExecuteNonQuery()

        ' 4. Set new room OCCUPIED
        Dim cmdNewRoom As New OleDb.OleDbCommand(
        "UPDATE Rooms SET Status = 'OCCUPIED' WHERE RoomID = ?", db)

        cmdNewRoom.Parameters.AddWithValue("?", newRoomID)
        cmdNewRoom.ExecuteNonQuery()

        MsgBox("Room transferred successfully!", MsgBoxStyle.Information)
        Me.Close()

    End Sub

    Private Sub btnTransferRoom_Click(sender As Object, e As EventArgs) Handles btnTransferRoom.Click
        If MsgBox("Transfer guest to new room?", MsgBoxStyle.YesNo) = MsgBoxResult.Yes Then
            TransferRoom(BookingID)
        End If

    End Sub

    Sub LoadAvailableRooms()

        Try
            If db.State = ConnectionState.Closed Then db.Open()

            Dim dt As New DataTable
            Dim sql As String = "SELECT RoomID, roomNumber & ' - ' & roomName AS RoomDisplay 
                            FROM Rooms 
                            WHERE Status = 'AVAILABLE'"

            Dim da As New OleDb.OleDbDataAdapter(sql, db)
            da.Fill(dt)

            cboRooms.DataSource = dt
            cboRooms.DisplayMember = "RoomDisplay"   ' what user sees
            cboRooms.ValueMember = "RoomID"          ' actual value

            cboRooms.SelectedIndex = -1 ' no default selection

        Catch ex As Exception
            MessageBox.Show("Error loading rooms: " & ex.Message)
        End Try

    End Sub
End Class
