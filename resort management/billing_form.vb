Public Class billing_form

    Public dtBookings As New DataTable
    Public dtHistory As New DataTable

    Private Sub billing_form_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        opendb()
        LoadBillingData()
        LoadHistoryData()
        RenderBillingCards(dtBookings)
    End Sub

    Private Sub billing_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Escape Then
            If MsgBox("Would you like to exit?", MsgBoxStyle.DefaultButton1 + vbYesNo, "Closing...") = MsgBoxResult.Yes Then
                main_form.Show()
                Me.Close()
            End If
            Exit Sub
        End If
    End Sub

    ' ======================================================
    ' LOAD ACTIVE (OCCUPIED) BOOKINGS
    ' ======================================================
    Sub LoadBillingData()
        dtBookings.Clear()
        Dim sql As String =
        "SELECT 
            b.bookingID, g.guestName, r.roomNumber, r.roomName,
            b.TotalRprice, b.amountPaid, b.TotalAmount,
            b.TotalFood, b.balance, b.status,
            b.[check-out], b.[check-in],
            b.[drivers room], b.[extra mattress]
        FROM ((Bookings b
            INNER JOIN guests g ON b.guestID = g.guestID)
            INNER JOIN Rooms r ON b.RoomID = r.RoomID)
        WHERE b.status = 'OCCUPIED'"

        Dim da As New OleDb.OleDbDataAdapter(sql, db)
        da.Fill(dtBookings)
    End Sub

    ' ======================================================
    ' LOAD HISTORY (CHECKED-OUT) BOOKINGS
    ' ======================================================

    Sub LoadHistoryData()
        dtHistory.Clear()

        Dim sql As String = "" &
        "SELECT b.bookingID, g.guestName, r.roomNumber, r.roomName, " &
        "b.TotalRprice, b.amountPaid, b.TotalAmount, " &
        "b.TotalFood, b.balance, b.status, " &
        "b.[check-out], b.[check-in], " &
        "b.[drivers room], b.[extra mattress] " &
        "FROM ((Bookings b " &
        "LEFT JOIN guests g ON b.guestID = g.guestID) " &
        "LEFT JOIN Rooms r ON IIf(b.RoomID = '' OR b.RoomID IS NULL, b.roomUsed, b.RoomID) = r.RoomID) " &
        "WHERE b.status = 'CHECKED-OUT' " &
        "ORDER BY b.[check-out] DESC"

        Try
            Dim da As New OleDb.OleDbDataAdapter(sql, db)
            da.Fill(dtHistory)

        Catch ex As Exception
            MsgBox("SQL Error: " & ex.Message)
        End Try
    End Sub

    ' ======================================================
    ' TAB BUTTONS — btnActive and btnHistory on your form
    ' ======================================================
    Private Sub btnActive_Click(sender As Object, e As EventArgs) Handles btnActive.Click
        btnActive.BackColor = Color.LightSkyBlue
        btnHistory.BackColor = Color.WhiteSmoke

        Dim searchText As String = txtSearch.Text.Trim.ToLower
        RenderBillingCards(dtBookings, searchText)
    End Sub

    Private Sub btnHistory_Click(sender As Object, e As EventArgs) Handles btnHistory.Click
        btnHistory.BackColor = Color.LightSkyBlue
        btnActive.BackColor = Color.WhiteSmoke

        Dim searchText As String = txtSearch.Text.Trim.ToLower

        RenderBillingCards(dtHistory, searchText)
    End Sub

    ' ======================================================
    ' SEARCH BOX — txtSearch on your form
    ' ======================================================
    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        Dim searchText As String = txtSearch.Text.Trim.ToLower

        ' Decide which table is currently active
        Dim currentTable As DataTable
        If btnActive.BackColor = Color.LightSkyBlue Then
            currentTable = dtBookings
        Else
            currentTable = dtHistory
        End If

        RenderBillingCards(currentTable, searchText)
    End Sub

    ' ======================================================
    ' RENDER CARDS — now accepts a DataTable + search filter
    ' ======================================================
    Sub RenderBillingCards(dt As DataTable, Optional searchFilter As String = "")
        FlowLayoutPanel1.Controls.Clear()

        For Each row As DataRow In dt.Rows

            ' --- SEARCH FILTER ---
            Dim guestName As String = row("guestName").ToString.ToLower
            Dim roomNum As String = row("roomNumber").ToString.ToLower
            Dim roomName As String = row("roomName").ToString.ToLower

            If searchFilter <> "" Then
                If Not guestName.Contains(searchFilter) AndAlso
                   Not roomNum.Contains(searchFilter) AndAlso
                   Not roomName.Contains(searchFilter) Then
                    Continue For  ' Skip this card — doesn't match search
                End If
            End If

            ' --- CARD SETUP ---
            Dim pnl As New Panel()
            pnl.Width = 400
            pnl.Height = 250
            pnl.BorderStyle = BorderStyle.FixedSingle
            pnl.BackColor = Color.White
            pnl.Padding = New Padding(10)
            pnl.Tag = row("bookingID").ToString
            pnl.Margin = New Padding(10)

            Dim nights As Integer = Math.Max(1, DateDiff(DateInterval.Day,
                                             CDate(row("check-in")),
                                             CDate(row("check-out"))))

            ' --- TOP PANEL ---
            Dim topPanel As New Panel()
            topPanel.Dock = DockStyle.Top
            topPanel.Height = 50

            Dim status As String = row("status").ToString.ToUpper
            Select Case status
                Case "OCCUPIED" : topPanel.BackColor = Color.LightSkyBlue
                Case "RESERVED" : topPanel.BackColor = Color.Yellow
                Case "PENDING" : topPanel.BackColor = Color.Red
                Case "CHECKED-OUT" : topPanel.BackColor = Color.Orange
                Case Else : topPanel.BackColor = Color.White
            End Select

            Dim lblGuest As New Label()
            lblGuest.Text = row("guestName").ToString
            lblGuest.Font = New Font("Segoe UI", 14, FontStyle.Bold)
            lblGuest.ForeColor = Color.Black
            lblGuest.AutoSize = True
            lblGuest.Location = New Point(10, 10)
            topPanel.Controls.Add(lblGuest)

            ' --- MIDDLE PANEL ---
            Dim midPanel As New Panel()
            midPanel.Dock = DockStyle.Fill
            midPanel.BackColor = Color.White

            Dim roomTotal As Decimal = If(IsDBNull(row("TotalAmount")) OrElse row("TotalAmount").ToString.Trim = "", 0D, CDec(row("TotalAmount")))
            Dim foodTotal As Decimal = If(IsDBNull(row("TotalFood")) OrElse row("TotalFood").ToString.Trim = "", 0D, CDec(row("TotalFood")))
            Dim amountPaid As Decimal = If(IsDBNull(row("amountPaid")) OrElse row("amountPaid").ToString.Trim = "", 0D, CDec(row("amountPaid")))
            Dim grandtotal As Decimal = roomTotal + foodTotal
            Dim balance As Decimal = grandtotal - amountPaid

            Dim lblRoom As New Label()
            lblRoom.Text = row("roomNumber") & " - " & row("roomName")
            lblRoom.Font = New Font("Segoe UI", 12, FontStyle.Regular)
            lblRoom.AutoSize = True
            lblRoom.Location = New Point(10, 10)

            Dim lblTotal As New Label()
            lblTotal.Text = "Total: ₱" & FormatNumber(grandtotal, 2)
            lblTotal.Font = New Font("Segoe UI", 12, FontStyle.Bold)
            lblTotal.AutoSize = True
            lblTotal.Location = New Point(10, 45)

            Dim lblPaid As New Label()
            lblPaid.Text = "Paid: ₱" & FormatNumber(row("amountPaid"), 2)
            lblPaid.Font = New Font("Segoe UI", 12, FontStyle.Regular)
            lblPaid.AutoSize = True
            lblPaid.Location = New Point(10, 80)

            Dim lblBalance As New Label()
            lblBalance.Text = "Balance: ₱" & FormatNumber(balance, 2)
            lblBalance.Font = New Font("Segoe UI", 12, FontStyle.Bold)
            lblBalance.AutoSize = True
            lblBalance.Location = New Point(10, 110)
            lblBalance.ForeColor = If(balance > 0, Color.DarkRed, Color.Green)

            midPanel.Controls.Add(lblRoom)
            midPanel.Controls.Add(lblTotal)
            midPanel.Controls.Add(lblPaid)
            midPanel.Controls.Add(lblBalance)

            ' --- BOTTOM PANEL ---
            Dim bottomPanel As New Panel()
            bottomPanel.Dock = DockStyle.Bottom
            bottomPanel.Height = 40
            bottomPanel.BackColor = Color.LightGray

            Dim lblCheckout As New Label()
            lblCheckout.Text = "Check-out: " & FormatDateTime(row("check-out"), DateFormat.ShortDate)
            lblCheckout.Font = New Font("Segoe UI", 11, FontStyle.Italic)
            lblCheckout.AutoSize = True
            lblCheckout.ForeColor = Color.DarkBlue
            lblCheckout.Location = New Point(10, 10)
            bottomPanel.Controls.Add(lblCheckout)

            ' --- ASSEMBLE CARD ---
            pnl.Controls.Add(midPanel)
            pnl.Controls.Add(bottomPanel)
            pnl.Controls.Add(topPanel)

            ' Pass Tag to all children so click works
            For Each c As Control In pnl.Controls
                c.Tag = pnl.Tag
            Next

            topPanel.Tag = pnl.Tag
            midPanel.Tag = pnl.Tag
            bottomPanel.Tag = pnl.Tag
            lblGuest.Tag = pnl.Tag
            lblRoom.Tag = pnl.Tag
            lblTotal.Tag = pnl.Tag
            lblPaid.Tag = pnl.Tag
            lblBalance.Tag = pnl.Tag
            lblCheckout.Tag = pnl.Tag

            AddClickHandler(pnl, row("bookingID").ToString)
            FlowLayoutPanel1.Controls.Add(pnl)
        Next

        ' Show message if no cards found
        If FlowLayoutPanel1.Controls.Count = 0 Then
            Dim lblEmpty As New Label()
            lblEmpty.Text = "No records found."
            lblEmpty.Font = New Font("Segoe UI", 28, FontStyle.Italic)
            lblEmpty.ForeColor = Color.White
            lblEmpty.AutoSize = True
            lblEmpty.Margin = New Padding(20)
            FlowLayoutPanel1.Controls.Add(lblEmpty)
        End If
    End Sub

    ' ======================================================
    ' CLICK HANDLERS (unchanged from your original)
    ' ======================================================
    Private Sub AddClickHandler(ctrl As Control, bookingID As String)
        ctrl.Tag = bookingID
        AddHandler ctrl.Click, AddressOf BillingCard_Click

        For Each c As Control In ctrl.Controls
            AddClickHandler(c, bookingID)
        Next
    End Sub

    Sub BillingCard_Click(sender As Object, e As EventArgs)
        Dim ctrl As Control = CType(sender, Control)

        While ctrl IsNot Nothing AndAlso ctrl.Tag Is Nothing
            ctrl = ctrl.Parent
        End While

        ' Check BEFORE using ctrl.Tag
        If ctrl Is Nothing Then
            MessageBox.Show("No Booking ID found!", "Error")
            Exit Sub
        End If

        Dim bookingID As String = ctrl.Tag.ToString

        Try
            Dim folio_form As New folio
            folio_form.SelectedBookingID = bookingID
            folio_form.ShowDialog()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
End Class