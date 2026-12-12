Imports System.Drawing.Drawing2D
Module global_functions
    Public Sub RecalculateBookingBalance(bookingID As String)

        Dim roomTotal As Decimal = 0
        Dim ordersTotal As Decimal = 0
        Dim driversTotal As Decimal = 0
        Dim mattressTotal As Decimal = 0
        Dim amountPaid As Decimal = 0
        Dim grandTotal As Decimal = 0
        Dim balance As Decimal = 0
        Dim nights As Integer = 1

        Try
            If db.State = ConnectionState.Closed Then db.Open()

            Dim cmd As New OleDb.OleDbCommand(
            "SELECT b.[check-in], b.[check-out], b.amountPaid,
                    b.[drivers room], b.[extra mattress], r.Price
             FROM (Bookings b
             INNER JOIN Rooms r ON b.RoomID = r.RoomID)
             WHERE b.bookingID = ?", db)

            cmd.Parameters.AddWithValue("?", bookingID)

            Dim rd = cmd.ExecuteReader()

            Dim checkIn As Date
            Dim checkOut As Date
            Dim pricePerNight As Decimal = 0
            Dim driversQty As Decimal = 0
            Dim mattressQty As Decimal = 0

            If rd.Read() Then

                checkIn = If(IsDBNull(rd("check-in")), Date.Today, CDate(rd("check-in")))
                checkOut = If(IsDBNull(rd("check-out")), Date.Today, CDate(rd("check-out")))

                amountPaid = If(IsDBNull(rd("amountPaid")), 0D, CDec(rd("amountPaid")))

                driversQty = If(IsDBNull(rd("drivers room")), 0D, CDec(rd("drivers room")))
                mattressQty = If(IsDBNull(rd("extra mattress")), 0D, CDec(rd("extra mattress")))

                pricePerNight = If(IsDBNull(rd("Price")), 0D, CDec(rd("Price")))

            End If

            rd.Close()

            ' Nights
            nights = DateDiff(DateInterval.Day, checkIn, checkOut)
            If nights <= 0 Then nights = 1

            ' Room
            roomTotal = pricePerNight * nights

            ' Add-ons
            Dim driverPrice = GetAmenityPrice("drivers Room")
            Dim mattressPrice = GetAmenityPrice("extra mattress")

            driversTotal = driversQty * driverPrice * nights
            mattressTotal = mattressQty * mattressPrice * nights

            ' Orders (SUM FIX)
            Dim cmd2 As New OleDb.OleDbCommand(
            "SELECT SUM([Total]) FROM guest_orders WHERE bookingID = ?", db)

            cmd2.Parameters.AddWithValue("?", bookingID)

            Dim result = cmd2.ExecuteScalar()
            ordersTotal = If(IsDBNull(result), 0D, CDec(result))

            ' Total
            grandTotal = roomTotal + ordersTotal + driversTotal + mattressTotal
            balance = grandTotal - amountPaid

            ' Update DB
            Dim cmd3 As New OleDb.OleDbCommand(
            "UPDATE Bookings 
             SET balance=?
             WHERE bookingID=?", db)


            cmd3.Parameters.AddWithValue("?", balance)
            cmd3.Parameters.AddWithValue("?", bookingID)

            cmd3.ExecuteNonQuery()

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub


    Public Function GetAmenityPrice(amenityName As String) As Decimal
        Dim price As Decimal = 0

        opendb_ammenities()

        Try
            If db6.State = ConnectionState.Closed Then db6.Open()
            tblextras = New OleDb.OleDbDataAdapter("SELECT price FROM ammenities WHERE [classification] Like '%" & amenityName & "%'", db6)
            dbds6 = New DataSet
            tblextras.Fill(dbds6, "ammenities")

            If dbds6.Tables("ammenities").Rows.Count > 0 Then
                price = dbds6.Tables("ammenities").Rows(0).Item("price")
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading amenity price: " & ex.Message)
        Finally
            If db6.State = ConnectionState.Open Then db6.Close()
        End Try
        Return price
    End Function

    ' Call this on any Panel or Form to make it rounded
    Public Sub SetRoundedCorners(ctrl As Control, radius As Integer)
        Dim path As New GraphicsPath()
        Dim r As Integer = radius

        path.AddArc(0, 0, r, r, 180, 90)                              ' Top-left
        path.AddArc(ctrl.Width - r, 0, r, r, 270, 90)                 ' Top-right
        path.AddArc(ctrl.Width - r, ctrl.Height - r, r, r, 0, 90)     ' Bottom-right
        path.AddArc(0, ctrl.Height - r, r, r, 90, 90)                 ' Bottom-left
        path.CloseFigure()

        ctrl.Region = New Region(path)
    End Sub
End Module
