Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Threading.Tasks

Public Class Form1


    Private ReadOnly gameTimer As New Timer()

    Private heroPos As PointF
    Private bossPos As PointF

    Private heroAttackAnim As Double = 0

    Private bossHealth As Integer = 500
    Private bossMaxHealth As Integer = 500

    Private bossFlashTimer As Double
    Private bossHealthBarTimer As Double
    Private heroFlashTimer As Double

    Private ReadOnly damageTexts As New List(Of DamageText)

    Private rand As New Random()



    Private heroTarget As PointF

    Private heroHealth As Integer = 150
    Private heroMaxHealth As Integer = 150

    Private heroPotionCount As Integer
    Private Const PotionHealAmount As Integer = 50
    Private Const MaxPotions As Integer = 99

    Private Const HeroSpeed As Single = 200.0F

    Private Const HeroAttackRange As Single = 50.0F


    Private Const HeroRadius As Single = 20.0F
    Private HeroLightRadius As Single = 260.0F


    Private heroKnockbackVelocity As PointF

    Private Const HeroKnockbackFriction As Single = 10.0F
    Private Const HeroKnockbackSpeed As Single = 700.0F

    Private Const MinimumWallImpactSpeed As Single = 180.0F
    Private Const WallImpactDamageMultiplier As Single = 0.02F

    Private wallImpactCooldown As Double

    Private Const BossRadius As Single = 60.0F
    Private Const HallwayHalfWidth As Single = 180.0F
    Private Const GridSize As Single = 40.0F


    Private Const DefaultBossFireballRange As Single = 135.0F
    Private Const DefaultBossPreferredDistance As Single = 75.0F
    Private Const DefaultBossSightRange As Single = 175.0F
    Private Const DefaultBossMeleeRange As Single = BossRadius + 10

    Private bossFireballRange As Single = DefaultBossFireballRange
    Private bossPreferredDistance As Single = DefaultBossPreferredDistance
    Private bossSightRange As Single = DefaultBossSightRange
    Private bossMeleeReach As Single = DefaultBossMeleeRange


    Private Const BossMoveSpeed As Single = 90.0F
    Private Const BossAttackInterval As Double = 1.25
    Private Const FireballSpeed As Single = 350.0F
    Private Const FireballDamage As Integer = 15
    Private Const BossMeleeDamage As Integer = 25
    Private Const BossKnockbackDistance As Single = 300.0F
    Private Const BossMeleeCooldown As Double = 1.0

    Private bossAttackTimer As Double
    Private bossMeleeTimer As Double
    Private bossActive As Boolean
    Private activeBossRangeHandle As BossRangeHandle

    Private ReadOnly undeads As New List(Of NpcState)
    Private selectedUndead As NpcState
    Private activeUndeadRangeHandle As NpcRangeHandle

    Private Shared ReadOnly UndeadDefinition As New NpcDefinition With {
        .MapType = MapObjectType.Undead,
        .DisplayName = "UNDEAD",
        .MaxHealth = 120,
        .Radius = 38.0F,
        .MoveSpeed = 52.0F,
        .SightRange = 150.0F,
        .PreferredDistance = 0.0F,
        .MeleeReach = 8.0F,
        .MeleeDamage = 10,
        .MeleeCooldown = 1.35,
        .Color = Color.DarkOliveGreen,
        .FlashColor = Color.White,
        .HealthBarColor = Color.OliveDrab
    }

    Const UndeadLeashDistance As Single = 5000.0F




    Private showBossRanges As Boolean = False


    Private pointerOnBoss As Boolean = False
    Private pointerOnUndead As NpcState

    Private ReadOnly Property ResetButtonBounds As Rectangle
        Get
            Return New Rectangle(
                (ClientSize.Width - 160) \ 2,
                ClientSize.Height \ 2 + 70,
                160,
                40)
        End Get
    End Property

    Private ReadOnly Property BossPlaced As Boolean
        Get
            For Each mapObject In mapObjects
                If mapObject.ObjectType = MapObjectType.Boss Then Return True
            Next

            Return False
        End Get
    End Property

    Private Enum BossRangeHandle
        None
        Fireball
        PreferredDistance
        Sight
        Melee
    End Enum

    Private Enum NpcRangeHandle
        None
        Sight
        Melee
    End Enum

    Private ReadOnly fireballs As New List(Of Fireball)



    Private mapEditorActive As Boolean
    Private selectionToolActive As Boolean = True
    Private selectedMapType As MapObjectType = MapObjectType.Wall
    Private selectedMapObject As MapObject
    Private isResizingMapObject As Boolean
    Private isMovingMapObject As Boolean
    Private resizeStart As PointF
    Private resizeOriginalBounds As RectangleF
    Private moveStart As PointF
    Private moveOriginalBounds As RectangleF
    Private editorPan As PointF
    Private editorZoom As Single = 1.0F
    Private ReadOnly mapObjects As New List(Of MapObject)

    Private ReadOnly originalMapObjects As New List(Of MapObject)


    Private ReadOnly Property CombatDistance As Single
        Get
            Return HeroRadius + BossRadius + HeroAttackRange
        End Get
    End Property


    Private ReadOnly Property BossMeleeDisplayRange As Single
        Get
            Return HeroRadius + BossRadius + bossMeleeReach
        End Get
    End Property



    Private pendingAttack As Boolean
    Private pendingUndead As NpcState

    Private attackCooldown As Double

    Private Const AttackCooldownDuration As Double = 0.25

    Private HeroCollisionRingPen As New Pen(Color.SkyBlue, 2)
    Private BossCollisionRingPen As New Pen(Color.Red, 2)
    Private MoveTargetPen As New Pen(Color.Yellow, 2)
    Private BossRangePen As New Pen(Color.DarkOrange, 2)
    Private BossPreferredDistancePen As New Pen(Color.Yellow, 2)
    Private BossSightRangePen As New Pen(Color.Purple, 2)
    Private BossMeleeRangePen As New Pen(Color.Red, 2)

    Private BossSightRangeBrush = New SolidBrush(Color.FromArgb(16, Color.Purple))


    Private windowManager As WindowManager

    Private fullscreenKeyDown As Boolean


    Private ReadOnly editorButtonFont As New Font(
    "Segoe UI Semibold",
    9.5F,
    FontStyle.Regular)

    Private ReadOnly editorInstructionFont As New Font(
    "Consolas Bold",
    12.0F,
    FontStyle.Regular)

    Private ReadOnly editorHeaderFont As New Font(
    "Segoe UI",
    12.0F,
    FontStyle.Bold)


    Private resource As ResourceManager

    Private audio As AudioController

    Private WithEvents AudioRestartTimer As Timer

    Private isClosing As Boolean


    Private glowPulse As Single = 0.0F
    Private glowDirection As Single = 0.05F


    Private Const FootstepFadeMs As Integer = 100
    Private Const FootstepStopDistance As Single = 25.0F



    Private Sub UpdateFootsteps()

        If heroHealth <= 0 Then

            audio?.StopFootsteps(FootstepFadeMs)
            Return

        End If

        Dim dx As Single =
        heroTarget.X - heroPos.X

        Dim dy As Single =
        heroTarget.Y - heroPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        Dim isMoving As Boolean =
        distance > FootstepStopDistance

        If isMoving Then

            audio?.PlayFootstepsLoop(FootstepFadeMs)

        Else

            audio?.StopFootsteps(FootstepFadeMs)

        End If

    End Sub

    Private Sub DrawUndeads(g As Graphics)
        For drawPass As Integer = 0 To 1
            For Each undead In undeads
                Dim drawDefeated As Boolean = drawPass = 0
                If (undead.Health <= 0) <> drawDefeated Then Continue For
            Dim color As Color = If(undead.Health <= 0, Color.Gray,
                                    If(undead.FlashTimer > 0, undead.Definition.FlashColor, undead.Definition.Color))
            Using brush As New SolidBrush(color), pen As New Pen(Color.Black, 2)
                g.FillEllipse(brush,
                    undead.Position.X - undead.Definition.Radius,
                    undead.Position.Y - undead.Definition.Radius,
                    undead.Definition.Radius * 2,
                    undead.Definition.Radius * 2)
                g.DrawEllipse(pen,
                    undead.Position.X - undead.Definition.Radius,
                    undead.Position.Y - undead.Definition.Radius,
                    undead.Definition.Radius * 2,
                    undead.Definition.Radius * 2)
            End Using

            Using f As New Font("Segoe UI", 9, FontStyle.Bold)
                Dim text = undead.Definition.DisplayName
                Dim size = g.MeasureString(text, f)
                g.DrawString(text, f, Brushes.OliveDrab,
                             undead.Position.X - size.Width / 2.0F,
                             undead.Position.Y + undead.Definition.Radius + 4)
            End Using

            If pointerOnUndead Is undead AndAlso undead.Health > 0 Then
                Dim outerAlpha As Integer = CInt(20 + glowPulse * 40)
                Dim innerAlpha As Integer = CInt(70 + glowPulse * 80)
                Using outerPen As New Pen(Color.FromArgb(outerAlpha, Color.YellowGreen), 10),
                      innerPen As New Pen(Color.FromArgb(innerAlpha, Color.LightGreen), 4),
                      ringPen As New Pen(Color.LightGreen, 2)
                    Dim radius = undead.Definition.Radius
                    g.DrawEllipse(outerPen,
                                  undead.Position.X - radius - 5,
                                  undead.Position.Y - radius - 5,
                                  radius * 2 + 10,
                                  radius * 2 + 10)
                    g.DrawEllipse(innerPen,
                                  undead.Position.X - radius - 2,
                                  undead.Position.Y - radius - 2,
                                  radius * 2 + 4,
                                  radius * 2 + 4)
                    g.DrawEllipse(ringPen,
                                  undead.Position.X - radius,
                                  undead.Position.Y - radius,
                                  radius * 2,
                                  radius * 2)
                End Using
            End If
            Next
        Next
    End Sub

    Private Sub DrawUndeadHealthBars(g As Graphics)
        Const width As Single = 90.0F
        Const height As Single = 9.0F

        For Each undead In undeads
            If undead.HealthBarTimer <= 0 OrElse undead.Health <= 0 Then Continue For
            Dim x = undead.Position.X - width / 2.0F
            Dim y = undead.Position.Y - undead.Definition.Radius - height - 5
            Dim pct = Math.Max(0.0F, Math.Min(1.0F, CSng(undead.Health) / undead.Definition.MaxHealth))
            g.FillRectangle(Brushes.Black, x - 1, y - 1, width + 2, height + 2)
            Using back As New SolidBrush(Color.DarkRed), fill As New SolidBrush(undead.Definition.HealthBarColor)
                g.FillRectangle(back, x, y, width, height)
                g.FillRectangle(fill, x, y, width * pct, height)
            End Using
            g.DrawRectangle(Pens.White, x, y, width, height)
        Next
    End Sub













    'Private Sub DrawUndeadRanges(g As Graphics)
    '    If Not showBossRanges OrElse selectedUndead Is Nothing Then Return

    '    For Each undead In undeads
    '        If undead IsNot selectedUndead Then Continue For
    '        Using sightBrush As New SolidBrush(Color.FromArgb(12, Color.OliveDrab)),
    '              sightPen As New Pen(Color.OliveDrab, 2),
    '              meleePen As New Pen(Color.YellowGreen, 2)
    '            g.FillEllipse(sightBrush,
    '                undead.Position.X - undead.SightRange,
    '                undead.Position.Y - undead.SightRange,
    '                undead.SightRange * 2,
    '                undead.SightRange * 2)
    '            g.DrawEllipse(sightPen,
    '                undead.Position.X - undead.SightRange,
    '                undead.Position.Y - undead.SightRange,
    '                undead.SightRange * 2,
    '                undead.SightRange * 2)
    '            Dim meleeRange = HeroRadius + undead.Definition.Radius + undead.Definition.MeleeReach
    '            g.DrawEllipse(meleePen,
    '                undead.Position.X - meleeRange,
    '                undead.Position.Y - meleeRange,
    '                meleeRange * 2,
    '                meleeRange * 2)

    '            If mapEditorActive AndAlso undead Is selectedUndead Then
    '                DrawNpcRangeHandle(g, selectedUndead, undead.SightRange, 270.0F, sightPen.Color)
    '                DrawNpcRangeHandle(g, selectedUndead, meleeRange, 90.0F, meleePen.Color)
    '            End If
    '        End Using
    '    Next
    'End Sub

    Private Sub DrawUndeadRanges(g As Graphics)

        If Not showBossRanges OrElse selectedUndead Is Nothing Then Return

        For Each undead In undeads

            If undead IsNot selectedUndead Then Continue For

            Using sightBrush As New SolidBrush(Color.FromArgb(12, Color.OliveDrab)),
              sightPen As New Pen(Color.OliveDrab, 2),
              meleePen As New Pen(Color.YellowGreen, 2)

                g.FillEllipse(
                sightBrush,
                undead.Position.X - undead.SightRange,
                undead.Position.Y - undead.SightRange,
                undead.SightRange * 2,
                undead.SightRange * 2)

                g.DrawEllipse(
                sightPen,
                undead.Position.X - undead.SightRange,
                undead.Position.Y - undead.SightRange,
                undead.SightRange * 2,
                undead.SightRange * 2)

                Dim meleeRange As Single =
                HeroRadius +
                undead.Definition.Radius +
                undead.MeleeReach

                g.DrawEllipse(
                meleePen,
                undead.Position.X - meleeRange,
                undead.Position.Y - meleeRange,
                meleeRange * 2,
                meleeRange * 2)

                If mapEditorActive Then

                    DrawNpcRangeHandle(
                    g,
                    selectedUndead,
                    undead.SightRange,
                    270.0F,
                    sightPen.Color)

                    DrawNpcRangeHandle(
                    g,
                    selectedUndead,
                    meleeRange,
                    90.0F,
                    meleePen.Color)

                End If

            End Using

        Next

    End Sub

























    Private Sub DrawNpcRangeHandle(g As Graphics, npc As NpcState, radius As Single,
                                   angle As Single, color As Color)
        Dim position = GetNpcHandlePosition(npc, radius, angle)
        Using brush As New SolidBrush(color)
            g.FillEllipse(brush, position.X - 7, position.Y - 7, 14, 14)
        End Using
    End Sub
    Private Sub InitAudio()

        resource.CreateAudioFilesAsNeeded()

        audio.InitAudio()

        InitAudioRestartTimer()

    End Sub

    Private Sub InitAudioRestartTimer()

        AudioRestartTimer = New Timer With {
            .Interval = 180000,
            .Enabled = True
        }

    End Sub

    Private Sub AudioRestartTimer_Tick(
        sender As Object,
        e As EventArgs) Handles AudioRestartTimer.Tick

        If isClosing Then Return

        audio.RestartAudioEngine()

    End Sub

    Protected Overrides Async Sub OnLoad(e As EventArgs)

        MyBase.OnLoad(e)

        SetStyle(
            ControlStyles.AllPaintingInWmPaint Or
            ControlStyles.UserPaint Or
            ControlStyles.OptimizedDoubleBuffer,
            True)

        DoubleBuffered = True
        KeyPreview = True


        windowManager = New WindowManager(Me)
        windowManager.Initialize()


        heroPos = New PointF(
            ClientSize.Width \ 2,
            ClientSize.Height - 120)

        heroTarget = heroPos

        bossPos = New PointF(
            ClientSize.Width \ 2,
            120)

        gameTimer.Interval = 16

        AddHandler gameTimer.Tick,
            AddressOf GameLoop

        gameTimer.Start()

        Dim mapPath As String = Path.Combine(Application.StartupPath, "map.dat")

        If Not File.Exists(mapPath) Then
            Try
                File.WriteAllText(mapPath, My.Resources.Resource1.map)
            Catch ex As IOException
                MessageBox.Show(Me, $"Unable to create the default map: {ex.Message}",
                                "Map Load", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End If

        Await Task.Delay(100)
        LoadMapFile(mapPath)

        mapPath = Path.Combine(Application.StartupPath, "map2.dat")

        If Not File.Exists(mapPath) Then
            Try
                File.WriteAllText(mapPath, My.Resources.Resource1.map2)
            Catch ex As IOException
                MessageBox.Show(Me, $"Unable to create map2: {ex.Message}",
                                "Map Load", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End If


        resource = New ResourceManager()

        audio = New AudioController()

        InitAudio()

    End Sub


    Private Sub ResetGame()

        audio.StopFootsteps(0)

        RestoreMap()

        For Each mapObject In mapObjects

            If mapObject.ObjectType = MapObjectType.Hero Then

                heroPos = New PointF(
                mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
                mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

                heroTarget = heroPos

            ElseIf mapObject.ObjectType = MapObjectType.Boss Then

                bossPos = New PointF(
                mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
                mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

            End If

        Next

        heroHealth = heroMaxHealth
        bossHealth = bossMaxHealth

        'ResetUndeads()

        heroPotionCount = 0

        bossActive = False

        bossAttackTimer = 0
        bossMeleeTimer = 0

        attackCooldown = 0

        heroAttackAnim = 0
        heroFlashTimer = 0

        bossFlashTimer = 0
        bossHealthBarTimer = 0

        wallImpactCooldown = 0

        heroKnockbackVelocity = PointF.Empty

        pendingAttack = False
        pendingUndead = Nothing

        activeBossRangeHandle = BossRangeHandle.None
        activeUndeadRangeHandle = NpcRangeHandle.None
        selectedUndead = Nothing

        fireballs.Clear()
        damageTexts.Clear()

        Invalidate()

    End Sub

    Private ReadOnly Property ViewportOffset As PointF
        Get
            If mapEditorActive Then Return editorPan

            Return GameplayViewportOffset
        End Get
    End Property

    Private ReadOnly Property GameplayViewportOffset As PointF
        Get
            Return New PointF(
                heroPos.X - ClientSize.Width / 2.0F,
                heroPos.Y - ClientSize.Height / 2.0F)
        End Get
    End Property

    Private Function ScreenToWorld(screenPoint As Point) As PointF
        Dim view = ViewportOffset
        Dim zoom As Single = If(mapEditorActive, editorZoom, 1.0F)

        Return New PointF(
            view.X + screenPoint.X / zoom,
            view.Y + screenPoint.Y / zoom)
    End Function

    Private Function SnapToGrid(value As Single) As Single
        Return CSng(Math.Floor(value / GridSize) * GridSize)
    End Function

    Private Function SnapPoint(point As PointF) As PointF
        Return New PointF(SnapToGrid(point.X), SnapToGrid(point.Y))
    End Function

    Private Function MapObjectAt(worldPoint As PointF) As MapObject
        Dim heroDistanceSquared As Single = DistanceSquared(heroPos, worldPoint)
        If heroDistanceSquared <= HeroRadius * HeroRadius Then
            Dim heroObject = FindHeroMapObject()
            If heroObject IsNot Nothing Then Return heroObject
        End If

        If BossPlaced AndAlso BossBounds.Contains(worldPoint) Then
            Dim bossObject = FindBossMapObject()
            If bossObject IsNot Nothing Then Return bossObject
        End If

        For i As Integer = undeads.Count - 1 To 0 Step -1
            Dim undead = undeads(i)
            If DistanceSquared(undead.Position, worldPoint) <= undead.Definition.Radius * undead.Definition.Radius Then
                Return undead.MapObject
            End If
        Next

        For i As Integer = mapObjects.Count - 1 To 0 Step -1
            If mapObjects(i).ObjectType <> MapObjectType.Floor AndAlso
               mapObjects(i).Bounds.Contains(worldPoint) Then
                Return mapObjects(i)
            End If
        Next

        For i As Integer = mapObjects.Count - 1 To 0 Step -1
            If mapObjects(i).ObjectType = MapObjectType.Floor AndAlso
               mapObjects(i).Bounds.Contains(worldPoint) Then
                Return mapObjects(i)
            End If
        Next

        Return Nothing
    End Function

    Private Function FindHeroMapObject() As MapObject
        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Hero Then Return mapObject
        Next

        Return Nothing
    End Function

    Private Function FindBossMapObject() As MapObject
        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Boss Then Return mapObject
        Next

        Return Nothing
    End Function

    Private Sub SyncSelectedMapObjectPosition()
        If selectedMapObject Is Nothing Then Return

        Dim center As New PointF(
            selectedMapObject.Bounds.X + selectedMapObject.Bounds.Width / 2.0F,
            selectedMapObject.Bounds.Y + selectedMapObject.Bounds.Height / 2.0F)

        If selectedMapObject.ObjectType = MapObjectType.Hero Then
            heroPos = center
            heroTarget = heroPos
        ElseIf selectedMapObject.ObjectType = MapObjectType.Boss Then
            bossPos = center
        ElseIf selectedMapObject.ObjectType = MapObjectType.Undead AndAlso selectedUndead IsNot Nothing Then
            selectedUndead.Position = center
        End If
    End Sub

    Private Sub GameLoop(
        sender As Object,
        e As EventArgs)

        Dim dt As Double = 0.016

        UpdateGame(dt)

        Invalidate()

    End Sub

    Private Sub UpdateGame(dt As Double)

        If mapEditorActive Then Return

        UpdateBossGlow(CSng(dt))

        UpdateHeroMovement(dt)

        UpdateFootsteps()


        UpdatePotionPickups()

        UpdateCombat()

        UpdateBossAI(dt)
        UpdateUndeadAI(dt)

        UpdateFireballs(dt)



        If attackCooldown > 0 Then

            attackCooldown -= dt

            If attackCooldown < 0 Then
                attackCooldown = 0
            End If

        End If

        If heroAttackAnim > 0 Then

            heroAttackAnim -= dt

        End If

        If bossFlashTimer > 0 Then

            bossFlashTimer -= dt

        End If

        If bossHealthBarTimer > 0 Then
            bossHealthBarTimer -= dt
        End If

        If heroFlashTimer > 0 Then
            heroFlashTimer -= dt
        End If

        For i As Integer =
            damageTexts.Count - 1 To 0 Step -1

            Dim dmg = damageTexts(i)

            dmg.Y -= CSng(50 * dt)

            dmg.Lifetime -= dt

            If dmg.Lifetime <= 0 Then

                damageTexts.RemoveAt(i)

            End If

        Next


        If wallImpactCooldown > 0 Then

            wallImpactCooldown -= dt

            If wallImpactCooldown < 0 Then
                wallImpactCooldown = 0
            End If

        End If

    End Sub



    Private Sub UpdateBossGlow(dt As Single)

        Const PulseSpeed As Single = 2.0F

        glowPulse += glowDirection * PulseSpeed * dt

        If glowPulse >= 1.0F Then

            glowPulse = 1.0F
            glowDirection = -1.0F

        ElseIf glowPulse <= 0.0F Then

            glowPulse = 0.0F
            glowDirection = 1.0F

        End If

    End Sub



    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)

        MyBase.OnMouseDown(e)

        If mapEditorActive Then
            HandleEditorMouseDown(e)
            Return
        End If

        If e.Button = MouseButtons.Left AndAlso
       (heroHealth <= 0 OrElse bossHealth <= 0) AndAlso
       ResetButtonBounds.Contains(e.Location) Then

            ResetGame()
            Return

        End If

        If e.Button <> MouseButtons.Left Then Return

        Dim worldPoint As PointF = ScreenToWorld(e.Location)

        If heroHealth <= 0 Then Return

        If BossPlaced AndAlso bossHealth > 0 AndAlso
       BossBounds.Contains(worldPoint) Then

            HandleBossClick()

        Else
             Dim undead = FindUndeadAt(worldPoint)
             If undead IsNot Nothing AndAlso undead.Health > 0 Then
                 HandleUndeadClick(undead)
             Else
                 pendingAttack = False
                 pendingUndead = Nothing
                 heroTarget = worldPoint
             End If

        End If

    End Sub


    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)

        MyBase.OnMouseMove(e)

        If BossPlaced AndAlso BossBounds.Contains(ScreenToWorld(e.Location)) Then

            pointerOnBoss = True
        Else

            pointerOnBoss = False

        End If

        pointerOnUndead = FindUndeadAt(ScreenToWorld(e.Location))
        If pointerOnUndead IsNot Nothing AndAlso pointerOnUndead.Health <= 0 Then
            pointerOnUndead = Nothing
        End If




        If activeBossRangeHandle <> BossRangeHandle.None Then

            UpdateBossRangeHandle(ScreenToWorld(e.Location))
            Invalidate()
            Return

        End If

        If activeUndeadRangeHandle <> NpcRangeHandle.None Then
            UpdateUndeadRangeHandle(ScreenToWorld(e.Location))
            Invalidate()
            Return
        End If

        If mapEditorActive AndAlso
       isMovingMapObject AndAlso
       selectedMapObject IsNot Nothing Then

            Dim current As PointF = ScreenToWorld(e.Location)
            Dim deltaX As Single = CSng(Math.Round((current.X - moveStart.X) / GridSize) * GridSize)
            Dim deltaY As Single = CSng(Math.Round((current.Y - moveStart.Y) / GridSize) * GridSize)

            selectedMapObject.Bounds = New RectangleF(
                moveOriginalBounds.X + deltaX,
                moveOriginalBounds.Y + deltaY,
                moveOriginalBounds.Width,
                moveOriginalBounds.Height)

            SyncSelectedMapObjectPosition()
            Invalidate()
            Return
        End If

        If mapEditorActive AndAlso
       isResizingMapObject AndAlso
       selectedMapObject IsNot Nothing Then

            Dim current As PointF =
            SnapPoint(ScreenToWorld(e.Location))

            Dim left As Single =
            Math.Min(resizeStart.X, current.X)

            Dim top As Single =
            Math.Min(resizeStart.Y, current.Y)

            Dim right As Single =
            Math.Max(resizeStart.X + GridSize,
                     current.X + GridSize)

            Dim bottom As Single =
            Math.Max(resizeStart.Y + GridSize,
                     current.Y + GridSize)

            selectedMapObject.Bounds = New RectangleF(
            left,
            top,
            Math.Max(GridSize, right - left),
            Math.Max(GridSize, bottom - top))

            If selectedMapObject.ObjectType = MapObjectType.Hero OrElse
           selectedMapObject.ObjectType = MapObjectType.Boss OrElse
           selectedMapObject.ObjectType = MapObjectType.Undead Then

                Dim placementCenter As New PointF(
                selectedMapObject.Bounds.X + selectedMapObject.Bounds.Width / 2.0F,
                selectedMapObject.Bounds.Y + selectedMapObject.Bounds.Height / 2.0F)

                If selectedMapObject.ObjectType = MapObjectType.Hero Then

                    heroPos = placementCenter
                    heroTarget = heroPos

                ElseIf selectedMapObject.ObjectType = MapObjectType.Boss Then

                    bossPos = placementCenter

                End If

                If selectedMapObject.ObjectType = MapObjectType.Undead AndAlso selectedUndead IsNot Nothing Then
                    selectedUndead.Position = placementCenter
                End If

            End If

            Invalidate()

        End If

    End Sub


    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)

        If mapEditorActive AndAlso e.Button = MouseButtons.Left Then
            isResizingMapObject = False
            isMovingMapObject = False
        End If

        If e.Button = MouseButtons.Left Then
            activeBossRangeHandle = BossRangeHandle.None
            activeUndeadRangeHandle = NpcRangeHandle.None
        End If

    End Sub


    Private Function GetHandlePosition(
    radius As Single,
    angleDegrees As Single) As PointF

        Dim radians As Double =
        angleDegrees * Math.PI / 180.0

        Return New PointF(
        bossPos.X + radius * CSng(Math.Cos(radians)),
        bossPos.Y + radius * CSng(Math.Sin(radians)))

    End Function






    'Private Function TryGetUndeadRangeHandle(worldPoint As PointF,
    '                                         ByRef rangeHandle As NpcRangeHandle) As Boolean
    '    If selectedUndead Is Nothing OrElse selectedUndead.Health <= 0 Then
    '        rangeHandle = NpcRangeHandle.None
    '        Return False
    '    End If

    '    Const handleRadius As Single = 12.0F
    '    If DistanceSquared(worldPoint, GetNpcHandlePosition(selectedUndead, selectedUndead.Definition.SightRange, 270.0F)) <= handleRadius * handleRadius Then
    '        rangeHandle = NpcRangeHandle.Sight
    '        Return True
    '    End If

    '    Dim meleeDisplayRange = HeroRadius + selectedUndead.Definition.Radius + selectedUndead.Definition.MeleeReach
    '    If DistanceSquared(worldPoint, GetNpcHandlePosition(selectedUndead, meleeDisplayRange, 90.0F)) <= handleRadius * handleRadius Then
    '        rangeHandle = NpcRangeHandle.Melee
    '        Return True
    '    End If

    '    rangeHandle = NpcRangeHandle.None
    '    Return False
    'End Function


    Private Function TryGetUndeadRangeHandle(
    worldPoint As PointF,
    ByRef rangeHandle As NpcRangeHandle) As Boolean

        If selectedUndead Is Nothing OrElse
       selectedUndead.Health <= 0 Then

            rangeHandle = NpcRangeHandle.None
            Return False

        End If

        Const handleRadius As Single = 12.0F

        If DistanceSquared(
        worldPoint,
        GetNpcHandlePosition(
            selectedUndead,
            selectedUndead.SightRange,
            270.0F)) <= handleRadius * handleRadius Then

            rangeHandle = NpcRangeHandle.Sight
            Return True

        End If

        Dim meleeDisplayRange As Single =
        HeroRadius +
        selectedUndead.Definition.Radius +
        selectedUndead.MeleeReach

        If DistanceSquared(
        worldPoint,
        GetNpcHandlePosition(
            selectedUndead,
            meleeDisplayRange,
            90.0F)) <= handleRadius * handleRadius Then

            rangeHandle = NpcRangeHandle.Melee
            Return True

        End If

        rangeHandle = NpcRangeHandle.None

        Return False

    End Function


























    Private Function GetNpcHandlePosition(npc As NpcState, radius As Single, angleDegrees As Single) As PointF
        Dim radians As Double = angleDegrees * Math.PI / 180.0
        Return New PointF(npc.Position.X + radius * CSng(Math.Cos(radians)),
                          npc.Position.Y + radius * CSng(Math.Sin(radians)))
    End Function


















    'Private Sub UpdateUndeadRangeHandle(worldPoint As PointF)
    '    If selectedUndead Is Nothing Then Return
    '    Dim dx = worldPoint.X - selectedUndead.Position.X
    '    Dim dy = worldPoint.Y - selectedUndead.Position.Y
    '    Dim radius = Math.Max(25.0F, Math.Min(2000.0F, CSng(Math.Sqrt(dx * dx + dy * dy))))

    '    Select Case activeUndeadRangeHandle
    '        Case NpcRangeHandle.Sight
    '            selectedUndead.Definition.SightRange = radius
    '        Case NpcRangeHandle.Melee
    '            selectedUndead.Definition.MeleeReach = Math.Max(5.0F, radius - HeroRadius - selectedUndead.Definition.Radius)
    '    End Select
    'End Sub




    'Private Sub UpdateUndeadRangeHandle(worldPoint As PointF)

    '    If selectedUndead Is Nothing Then Return

    '    Dim dx = worldPoint.X - selectedUndead.Position.X
    '    Dim dy = worldPoint.Y - selectedUndead.Position.Y

    '    Dim radius =
    '    Math.Max(
    '        25.0F,
    '        Math.Min(
    '            2000.0F,
    '            CSng(Math.Sqrt(dx * dx + dy * dy))))

    '    Select Case activeUndeadRangeHandle

    '        Case NpcRangeHandle.Sight

    '            selectedUndead.SightRange = radius

    '        Case NpcRangeHandle.Melee

    '            selectedUndead.MeleeReach =
    '            Math.Max(
    '                5.0F,
    '                radius -
    '                HeroRadius -
    '                selectedUndead.Definition.Radius)

    '    End Select

    'End Sub




    Private Sub UpdateUndeadRangeHandle(worldPoint As PointF)

        If selectedUndead Is Nothing Then Return

        Dim dx = worldPoint.X - selectedUndead.Position.X
        Dim dy = worldPoint.Y - selectedUndead.Position.Y

        Dim radius =
        Math.Max(
            25.0F,
            Math.Min(
                2000.0F,
                CSng(Math.Sqrt(dx * dx + dy * dy))))

        Select Case activeUndeadRangeHandle

            Case NpcRangeHandle.Sight

                selectedUndead.SightRange = radius
                selectedUndead.MapObject.SightRange = radius

            Case NpcRangeHandle.Melee

                Dim meleeValue =
                Math.Max(
                    5.0F,
                    radius -
                    HeroRadius -
                    selectedUndead.Definition.Radius)

                selectedUndead.MeleeReach = meleeValue
                selectedUndead.MapObject.MeleeReach = meleeValue

        End Select

    End Sub


































    Private Function TryGetBossRangeHandle(
    worldPoint As PointF,
    ByRef rangeHandle As BossRangeHandle) As Boolean

        If Not BossPlaced Then
            rangeHandle = BossRangeHandle.None
            Return False
        End If

        Const handleRadius As Single = 12.0F

        Dim handleDistanceSquared As Single =
        handleRadius * handleRadius

        Dim sightHandle As PointF =
        GetHandlePosition(
            bossSightRange,
            270.0F)

        If DistanceSquared(worldPoint, sightHandle) <= handleDistanceSquared Then

            rangeHandle = BossRangeHandle.Sight
            Return True

        End If

        Dim fireballHandle As PointF =
        GetHandlePosition(
            bossFireballRange,
            0.0F)

        If DistanceSquared(worldPoint, fireballHandle) <= handleDistanceSquared Then

            rangeHandle = BossRangeHandle.Fireball
            Return True

        End If

        Dim preferredHandle As PointF =
        GetHandlePosition(
            bossPreferredDistance,
            180.0F)

        If DistanceSquared(worldPoint, preferredHandle) <= handleDistanceSquared Then

            rangeHandle = BossRangeHandle.PreferredDistance
            Return True

        End If

        Dim meleeHandle As PointF =
        GetHandlePosition(
            BossMeleeDisplayRange,
            90.0F)

        If DistanceSquared(worldPoint, meleeHandle) <= handleDistanceSquared Then

            rangeHandle = BossRangeHandle.Melee
            Return True

        End If

        rangeHandle = BossRangeHandle.None

        Return False

    End Function



    Private Sub UpdateBossRangeHandle(worldPoint As PointF)

        Dim dx As Single = worldPoint.X - bossPos.X
        Dim dy As Single = worldPoint.Y - bossPos.Y
        Dim radius As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
        radius = Math.Max(25.0F, Math.Min(2000.0F, radius))

        Select Case activeBossRangeHandle
            Case BossRangeHandle.Fireball
                bossFireballRange = radius
            Case BossRangeHandle.PreferredDistance
                bossPreferredDistance = radius
            Case BossRangeHandle.Sight
                bossSightRange = radius

            Case BossRangeHandle.Melee

                bossMeleeReach =
                    Math.Max(
                        5.0F,
                        radius - (HeroRadius + BossRadius))
        End Select

    End Sub

    Private Function DistanceSquared(first As PointF, second As PointF) As Single

        Dim dx As Single = first.X - second.X
        Dim dy As Single = first.Y - second.Y
        Return dx * dx + dy * dy

    End Function

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)


        If e.KeyCode = Keys.F OrElse e.KeyCode = Keys.F11 Then
            If fullscreenKeyDown Then Return

            fullscreenKeyDown = True

            windowManager.ToggleFullscreen()
            Return
        End If


        If e.Control AndAlso e.KeyCode = Keys.H Then

            showBossRanges = Not showBossRanges

            If Not showBossRanges Then
                activeBossRangeHandle = BossRangeHandle.None
                activeUndeadRangeHandle = NpcRangeHandle.None
            End If

            Invalidate()
            Return

        End If



        If e.KeyCode = Keys.E Then
            If Not mapEditorActive Then
                editorPan = GameplayViewportOffset
            End If

            mapEditorActive = Not mapEditorActive
            showBossRanges = Not showBossRanges

            isResizingMapObject = False
            selectedMapObject = Nothing
            selectedUndead = Nothing
            isMovingMapObject = False
            activeUndeadRangeHandle = NpcRangeHandle.None
            Invalidate()
            Return
        End If


        If e.Control AndAlso e.KeyCode = Keys.S Then
            SaveMap()
            Return

        End If

        If e.Control AndAlso e.KeyCode = Keys.O Then
            OpenMap()
            Return

        End If


        If e.KeyCode = Keys.Q Then

            UseHealthPotion()

            Return

        End If



        If Not mapEditorActive Then Return

        Select Case e.KeyCode
            Case Keys.Add, Keys.Oemplus
                SetEditorZoom(editorZoom * 1.25F)
            Case Keys.Subtract, Keys.OemMinus
                SetEditorZoom(editorZoom / 1.25F)
            Case Keys.D0, Keys.NumPad0
                SetEditorZoom(1.0F)
            Case Keys.Left
                editorPan.X -= GridSize
            Case Keys.Right
                editorPan.X += GridSize
            Case Keys.Up
                editorPan.Y -= GridSize
            Case Keys.Down
                editorPan.Y += GridSize
            Case Keys.Delete
                If selectedMapObject IsNot Nothing Then


                    'If selectedMapObject.ObjectType = MapObjectType.Undead Then
                    '    Dim removedUndead = FindUndeadForMapObject(selectedMapObject)
                    '    If removedUndead IsNot Nothing Then undeads.Remove(removedUndead)
                    '    If pointerOnUndead Is removedUndead Then pointerOnUndead = Nothing
                    'End If

                    If selectedMapObject.ObjectType = MapObjectType.Undead Then

                        Dim removedUndead = FindUndeadForMapObject(selectedMapObject)

                        If removedUndead IsNot Nothing Then

                            undeads.Remove(removedUndead)

                            If pendingUndead Is removedUndead Then

                                pendingUndead = Nothing
                                pendingAttack = False

                            End If

                        End If

                        If pointerOnUndead Is removedUndead Then
                            pointerOnUndead = Nothing
                        End If

                    End If



                    mapObjects.Remove(selectedMapObject)
                    selectedMapObject = Nothing
                    selectedUndead = Nothing
                    isMovingMapObject = False

                End If


        End Select


        Invalidate()
    End Sub


    Private Sub UseHealthPotion()

        If heroPotionCount <= 0 Then Return
        If heroHealth <= 0 Then Return
        If heroHealth >= heroMaxHealth Then Return

        heroPotionCount -= 1

        heroHealth =
        Math.Min(
            heroMaxHealth,
            heroHealth + PotionHealAmount)

        damageTexts.Add(New DamageText With {
        .X = heroPos.X,
        .Y = heroPos.Y - 50,
        .Value = -PotionHealAmount,
        .Lifetime = 1.0
    })

    End Sub


    'Private Sub RestoreMap()

    '    mapObjects.Clear()

    '    For Each source In originalMapObjects

    '        mapObjects.Add(
    '        New MapObject With {
    '            .ObjectType = source.ObjectType,
    '            .Bounds = source.Bounds,
    '            .LightRadius = source.LightRadius,
    '            .LightColor = source.LightColor
    '        })

    '    Next

    'End Sub



    'Private Sub RestoreMap()

    '    mapObjects.Clear()

    '    For Each source In originalMapObjects

    '        mapObjects.Add(
    '        New MapObject With {
    '            .ObjectType = source.ObjectType,
    '            .Bounds = source.Bounds,
    '            .LightRadius = source.LightRadius,
    '            .LightColor = source.LightColor
    '        })

    '    Next

    '    ResetUndeads()

    'End Sub


    Private Sub RestoreMap()

        mapObjects.Clear()

        For Each source In originalMapObjects

            mapObjects.Add(
            New MapObject With {
                .ObjectType = source.ObjectType,
                .Bounds = source.Bounds,
                .LightRadius = source.LightRadius,
                .LightColor = source.LightColor,
                .SightRange = source.SightRange,
                .MeleeReach = source.MeleeReach
            })

        Next

        ResetUndeads()

    End Sub




































    'Private Sub SaveMap()

    '    Using dialog As New SaveFileDialog With {
    '        .InitialDirectory = Application.StartupPath,
    '        .Filter = "Map data (*.dat)|*.dat|All files (*.*)|*.*",
    '        .DefaultExt = "dat",
    '        .AddExtension = True,
    '        .FileName = "map.dat"
    '    }
    '        If dialog.ShowDialog(Me) <> DialogResult.OK Then Return

    '        Try
    '            EnsureSingleHeroPlacement()

    '            Using writer As New StreamWriter(dialog.FileName, False)




    '                'For Each mapObject In mapObjects
    '                '    writer.WriteLine(String.Join("|", {
    '                '        mapObject.ObjectType.ToString(),
    '                '        mapObject.Bounds.X.ToString(CultureInfo.InvariantCulture),
    '                '        mapObject.Bounds.Y.ToString(CultureInfo.InvariantCulture),
    '                '        mapObject.Bounds.Width.ToString(CultureInfo.InvariantCulture),
    '                '        mapObject.Bounds.Height.ToString(CultureInfo.InvariantCulture)}))
    '                'Next

    '                For Each mapObject In mapObjects

    '                    If mapObject.ObjectType = MapObjectType.Undead Then

    '                        writer.WriteLine(String.Join("|", {
    '                            mapObject.ObjectType.ToString(),
    '                            mapObject.Bounds.X.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Y.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Width.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Height.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.SightRange.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.MeleeReach.ToString(CultureInfo.InvariantCulture)
    '                        }))

    '                    Else

    '                        writer.WriteLine(String.Join("|", {
    '                            mapObject.ObjectType.ToString(),
    '                            mapObject.Bounds.X.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Y.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Width.ToString(CultureInfo.InvariantCulture),
    '                            mapObject.Bounds.Height.ToString(CultureInfo.InvariantCulture)
    '                        }))

    '                    End If

    '                Next




    '                writer.WriteLine(String.Join("|", {
    '                    "Setting",
    '                    "BossFireballRange",
    '                    bossFireballRange.ToString(CultureInfo.InvariantCulture)}))
    '                writer.WriteLine(String.Join("|", {
    '                    "Setting",
    '                    "BossPreferredDistance",
    '                    bossPreferredDistance.ToString(CultureInfo.InvariantCulture)}))
    '                writer.WriteLine(String.Join("|", {
    '                    "Setting",
    '                    "BossSightRange",
    '                    bossSightRange.ToString(CultureInfo.InvariantCulture)}))
    '                writer.WriteLine(String.Join("|", {
    '                    "Setting",
    '                    "BossMeleeReach",
    '                    bossMeleeReach.ToString(CultureInfo.InvariantCulture)}))
    '                'writer.WriteLine(String.Join("|", {
    '                '    "Setting",
    '                '    "UndeadSightRange",
    '                '    UndeadDefinition.SightRange.ToString(CultureInfo.InvariantCulture)}))
    '                'writer.WriteLine(String.Join("|", {
    '                '    "Setting",
    '                '    "UndeadMeleeReach",
    '                '    UndeadDefinition.MeleeReach.ToString(CultureInfo.InvariantCulture)}))


    '            End Using
    '        Catch ex As IOException
    '            MessageBox.Show(Me, $"Unable to save the map: {ex.Message}",
    '                            "Save Map", MessageBoxButtons.OK, MessageBoxIcon.Error)
    '        End Try
    '    End Using

    'End Sub

    Private Sub SaveMap()

        Using dialog As New SaveFileDialog With {
        .InitialDirectory = Application.StartupPath,
        .Filter = "Map data (*.dat)|*.dat|All files (*.*)|*.*",
        .DefaultExt = "dat",
        .AddExtension = True,
        .FileName = "map.dat"
    }

            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return

            Try

                EnsureSingleHeroPlacement()

                Using writer As New StreamWriter(dialog.FileName, False)

                    For Each mapObject In mapObjects

                        If mapObject.ObjectType = MapObjectType.Undead Then

                            writer.WriteLine(String.Join("|", {
                            mapObject.ObjectType.ToString(),
                            mapObject.Bounds.X.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Y.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Width.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Height.ToString(CultureInfo.InvariantCulture),
                            mapObject.SightRange.ToString(CultureInfo.InvariantCulture),
                            mapObject.MeleeReach.ToString(CultureInfo.InvariantCulture)
                        }))

                        Else

                            writer.WriteLine(String.Join("|", {
                            mapObject.ObjectType.ToString(),
                            mapObject.Bounds.X.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Y.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Width.ToString(CultureInfo.InvariantCulture),
                            mapObject.Bounds.Height.ToString(CultureInfo.InvariantCulture)
                        }))

                        End If

                    Next

                    writer.WriteLine(String.Join("|", {
                    "Setting",
                    "BossFireballRange",
                    bossFireballRange.ToString(CultureInfo.InvariantCulture)}))

                    writer.WriteLine(String.Join("|", {
                    "Setting",
                    "BossPreferredDistance",
                    bossPreferredDistance.ToString(CultureInfo.InvariantCulture)}))

                    writer.WriteLine(String.Join("|", {
                    "Setting",
                    "BossSightRange",
                    bossSightRange.ToString(CultureInfo.InvariantCulture)}))

                    writer.WriteLine(String.Join("|", {
                    "Setting",
                    "BossMeleeReach",
                    bossMeleeReach.ToString(CultureInfo.InvariantCulture)}))

                End Using

            Catch ex As IOException

                MessageBox.Show(
                Me,
                $"Unable to save the map: {ex.Message}",
                "Save Map",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

            End Try

        End Using

    End Sub













    Private Sub OpenMap()

        Using dialog As New OpenFileDialog With {
            .InitialDirectory = Application.StartupPath,
            .Filter = "Map data (*.dat)|*.dat|All files (*.*)|*.*",
            .DefaultExt = "dat",
            .CheckFileExists = True,
            .FileName = "map.dat"
        }
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return

            LoadMapFile(dialog.FileName)
        End Using

    End Sub

    'Private Sub LoadMapFile(filePath As String)

    '    Dim loadedObjects As New List(Of MapObject)

    '    Try
    '        bossFireballRange = DefaultBossFireballRange
    '        bossPreferredDistance = DefaultBossPreferredDistance
    '        bossSightRange = DefaultBossSightRange
    '        bossMeleeReach = DefaultBossMeleeRange
    '        UndeadDefinition.SightRange = 150.0F
    '        UndeadDefinition.MeleeReach = 8.0F

    '        For Each line As String In File.ReadLines(filePath)
    '            If String.IsNullOrWhiteSpace(line) Then Continue For

    '            Dim fields() As String = line.Split("|"c)

    '            If fields.Length = 3 AndAlso fields(0) = "Setting" Then
    '                Dim settingValue As Single
    '                If Single.TryParse(fields(2), NumberStyles.Float,
    '                                   CultureInfo.InvariantCulture, settingValue) Then
    '                    Select Case fields(1)
    '                        Case "BossFireballRange"
    '                            bossFireballRange = Math.Max(25.0F, Math.Min(2000.0F, settingValue))
    '                        Case "BossPreferredDistance"
    '                            bossPreferredDistance = Math.Max(25.0F, Math.Min(2000.0F, settingValue))
    '                        Case "BossSightRange"
    '                            bossSightRange = Math.Max(25.0F, Math.Min(2000.0F, settingValue))

    '                        Case "BossMeleeRange",
    '                             "BossMeleeReach"

    '                            bossMeleeReach =
    '                                Math.Max(
    '                                    5.0F,
    '                                    Math.Min(2000.0F, settingValue))

    '                        Case "UndeadSightRange"
    '                            UndeadDefinition.SightRange = Math.Max(25.0F, Math.Min(2000.0F, settingValue))
    '                        Case "UndeadMeleeReach"
    '                            UndeadDefinition.MeleeReach = Math.Max(5.0F, Math.Min(2000.0F, settingValue))

    '                    End Select
    '                End If

    '                Continue For
    '            End If









    '            If fields.Length = 7 Then

    '                Dim objectType As MapObjectType

    '                If [Enum].TryParse(fields(0), objectType) AndAlso
    '   objectType = MapObjectType.Undead Then

    '                    Dim x As Single
    '                    Dim y As Single
    '                    Dim width As Single
    '                    Dim height As Single
    '                    Dim sightRange As Single
    '                    Dim meleeReach As Single

    '                    If Single.TryParse(fields(1), NumberStyles.Float, CultureInfo.InvariantCulture, x) AndAlso
    '       Single.TryParse(fields(2), NumberStyles.Float, CultureInfo.InvariantCulture, y) AndAlso
    '       Single.TryParse(fields(3), NumberStyles.Float, CultureInfo.InvariantCulture, width) AndAlso
    '       Single.TryParse(fields(4), NumberStyles.Float, CultureInfo.InvariantCulture, height) AndAlso
    '       Single.TryParse(fields(5), NumberStyles.Float, CultureInfo.InvariantCulture, sightRange) AndAlso
    '       Single.TryParse(fields(6), NumberStyles.Float, CultureInfo.InvariantCulture, meleeReach) Then

    '                        loadedObjects.Add(New MapObject With {
    '            .ObjectType = MapObjectType.Undead,
    '            .Bounds = New RectangleF(x, y, width, height),
    '            .SightRange = sightRange,
    '            .MeleeReach = meleeReach
    '        })

    '                    End If

    '                    Continue For

    '                End If

    '            End If









    '            If fields.Length <> 5 Then Continue For

    '            Dim objectType As MapObjectType
    '            Dim x As Single
    '            Dim y As Single
    '            Dim width As Single
    '            Dim height As Single

    '            If Not [Enum].TryParse(fields(0), objectType) OrElse
    '               Not Single.TryParse(fields(1), NumberStyles.Float, CultureInfo.InvariantCulture, x) OrElse
    '               Not Single.TryParse(fields(2), NumberStyles.Float, CultureInfo.InvariantCulture, y) OrElse
    '               Not Single.TryParse(fields(3), NumberStyles.Float, CultureInfo.InvariantCulture, width) OrElse
    '               Not Single.TryParse(fields(4), NumberStyles.Float, CultureInfo.InvariantCulture, height) Then
    '                Continue For
    '            End If

    '            If width <= 0 OrElse height <= 0 Then Continue For

    '            loadedObjects.Add(New MapObject With {
    '                .ObjectType = objectType,
    '                .Bounds = New RectangleF(x, y, width, height)
    '            })
    '        Next

    '        'mapObjects.Clear()
    '        'mapObjects.AddRange(loadedObjects)

    '        mapObjects.Clear()
    '        mapObjects.AddRange(loadedObjects)

    '        originalMapObjects.Clear()

    '        For Each obj In loadedObjects

    '            originalMapObjects.Add(
    '                New MapObject With {
    '                    .ObjectType = obj.ObjectType,
    '                    .Bounds = obj.Bounds,
    '                    .LightRadius = obj.LightRadius,
    '                    .LightColor = obj.LightColor
    '                })

    '        Next




    '        EnsureSingleHeroPlacement()
    '        bossActive = False
    '        bossAttackTimer = 0
    '        ResetUndeads()

    '        For Each mapObject In mapObjects
    '            If mapObject.ObjectType = MapObjectType.Hero Then
    '                heroPos = New PointF(
    '                    mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
    '                    mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)
    '                heroTarget = heroPos
    '            ElseIf mapObject.ObjectType = MapObjectType.Boss Then
    '                bossPos = New PointF(
    '                    mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
    '                    mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)
    '            End If
    '        Next

    '        selectedMapObject = Nothing
    '        isResizingMapObject = False
    '        Invalidate()
    '    Catch ex As IOException
    '        MessageBox.Show(Me, $"Unable to open the map: {ex.Message}",
    '                        "Open Map", MessageBoxButtons.OK, MessageBoxIcon.Error)
    '    End Try

    'End Sub



    Private Sub LoadMapFile(filePath As String)

        Dim loadedObjects As New List(Of MapObject)

        Try

            bossFireballRange = DefaultBossFireballRange
            bossPreferredDistance = DefaultBossPreferredDistance
            bossSightRange = DefaultBossSightRange
            bossMeleeReach = DefaultBossMeleeRange

            UndeadDefinition.SightRange = 150.0F
            UndeadDefinition.MeleeReach = 8.0F

            For Each line As String In File.ReadLines(filePath)

                If String.IsNullOrWhiteSpace(line) Then
                    Continue For
                End If

                Dim fields() As String = line.Split("|"c)

                ' ==================================================
                ' Settings
                ' ==================================================

                If fields.Length = 3 AndAlso
               fields(0) = "Setting" Then

                    Dim settingValue As Single

                    If Single.TryParse(
                    fields(2),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    settingValue) Then

                        Select Case fields(1)

                            Case "BossFireballRange"

                                bossFireballRange =
                                Math.Max(
                                    25.0F,
                                    Math.Min(2000.0F, settingValue))

                            Case "BossPreferredDistance"

                                bossPreferredDistance =
                                Math.Max(
                                    25.0F,
                                    Math.Min(2000.0F, settingValue))

                            Case "BossSightRange"

                                bossSightRange =
                                Math.Max(
                                    25.0F,
                                    Math.Min(2000.0F, settingValue))

                            Case "BossMeleeRange",
                             "BossMeleeReach"

                                bossMeleeReach =
                                Math.Max(
                                    5.0F,
                                    Math.Min(2000.0F, settingValue))

                        ' Backward compatibility
                            Case "UndeadSightRange"

                                UndeadDefinition.SightRange =
                                Math.Max(
                                    25.0F,
                                    Math.Min(2000.0F, settingValue))

                            Case "UndeadMeleeReach"

                                UndeadDefinition.MeleeReach =
                                Math.Max(
                                    5.0F,
                                    Math.Min(2000.0F, settingValue))

                        End Select

                    End If

                    Continue For

                End If

                ' ==================================================
                ' New format:
                ' Undead|x|y|w|h|sight|melee
                ' ==================================================

                If fields.Length = 7 Then

                    Dim objectType As MapObjectType

                    If [Enum].TryParse(fields(0), objectType) AndAlso
                   objectType = MapObjectType.Undead Then

                        Dim x As Single
                        Dim y As Single
                        Dim width As Single
                        Dim height As Single
                        Dim sightRange As Single
                        Dim meleeReach As Single

                        If Single.TryParse(fields(1), NumberStyles.Float, CultureInfo.InvariantCulture, x) AndAlso
                       Single.TryParse(fields(2), NumberStyles.Float, CultureInfo.InvariantCulture, y) AndAlso
                       Single.TryParse(fields(3), NumberStyles.Float, CultureInfo.InvariantCulture, width) AndAlso
                       Single.TryParse(fields(4), NumberStyles.Float, CultureInfo.InvariantCulture, height) AndAlso
                       Single.TryParse(fields(5), NumberStyles.Float, CultureInfo.InvariantCulture, sightRange) AndAlso
                       Single.TryParse(fields(6), NumberStyles.Float, CultureInfo.InvariantCulture, meleeReach) Then

                            loadedObjects.Add(
                            New MapObject With {
                                .ObjectType = MapObjectType.Undead,
                                .Bounds = New RectangleF(
                                    x,
                                    y,
                                    width,
                                    height),
                                .SightRange = sightRange,
                                .MeleeReach = meleeReach
                            })

                        End If

                        Continue For

                    End If

                End If

                ' ==================================================
                ' Original format:
                ' Type|x|y|w|h
                ' ==================================================

                If fields.Length <> 5 Then
                    Continue For
                End If

                Dim legacyType As MapObjectType
                Dim lx As Single
                Dim ly As Single
                Dim lw As Single
                Dim lh As Single

                If Not [Enum].TryParse(
                fields(0),
                legacyType) OrElse
               Not Single.TryParse(
                   fields(1),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   lx) OrElse
               Not Single.TryParse(
                   fields(2),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   ly) OrElse
               Not Single.TryParse(
                   fields(3),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   lw) OrElse
               Not Single.TryParse(
                   fields(4),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   lh) Then

                    Continue For

                End If

                If lw <= 0 OrElse lh <= 0 Then
                    Continue For
                End If

                loadedObjects.Add(
                New MapObject With {
                    .ObjectType = legacyType,
                    .Bounds = New RectangleF(
                        lx,
                        ly,
                        lw,
                        lh),
                    .SightRange = UndeadDefinition.SightRange,
                    .MeleeReach = UndeadDefinition.MeleeReach
                })

            Next

            mapObjects.Clear()
            mapObjects.AddRange(loadedObjects)

            originalMapObjects.Clear()

            For Each obj In loadedObjects

                originalMapObjects.Add(
                New MapObject With {
                    .ObjectType = obj.ObjectType,
                    .Bounds = obj.Bounds,
                    .LightRadius = obj.LightRadius,
                    .LightColor = obj.LightColor,
                    .SightRange = obj.SightRange,
                    .MeleeReach = obj.MeleeReach
                })

            Next

            EnsureSingleHeroPlacement()

            bossActive = False
            bossAttackTimer = 0

            ResetUndeads()

            For Each mapObject In mapObjects

                If mapObject.ObjectType = MapObjectType.Hero Then

                    heroPos = New PointF(
                    mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
                    mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

                    heroTarget = heroPos

                ElseIf mapObject.ObjectType = MapObjectType.Boss Then

                    bossPos = New PointF(
                    mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
                    mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

                End If

            Next

            selectedMapObject = Nothing
            selectedUndead = Nothing
            isResizingMapObject = False
            isMovingMapObject = False

            Invalidate()

        Catch ex As IOException

            MessageBox.Show(
            Me,
            $"Unable to open the map: {ex.Message}",
            "Open Map",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End Try

    End Sub








































    'Private Sub ResetUndeads()
    '    undeads.Clear()

    '    For Each mapObject In mapObjects
    '        If mapObject.ObjectType <> MapObjectType.Undead Then Continue For

    '        undeads.Add(New NpcState With {
    '            .Definition = UndeadDefinition,
    '            .MapObject = mapObject,
    '            .Position = New PointF(
    '                mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
    '                mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F),
    '            .Health = UndeadDefinition.MaxHealth
    '        })
    '    Next
    'End Sub


    'Private Sub ResetUndeads()

    '    undeads.Clear()

    '    For Each mapObject In mapObjects

    '        If mapObject.ObjectType <> MapObjectType.Undead Then
    '            Continue For
    '        End If

    '        undeads.Add(New NpcState With {
    '        .Definition = UndeadDefinition,
    '        .MapObject = mapObject,
    '        .Position = New PointF(
    '            mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
    '            mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F),
    '        .Health = UndeadDefinition.MaxHealth,
    '        .SightRange = UndeadDefinition.SightRange,
    '        .MeleeReach = UndeadDefinition.MeleeReach
    '    })

    '    Next

    'End Sub

    Private Sub ResetUndeads()

        undeads.Clear()

        For Each mapObject In mapObjects

            If mapObject.ObjectType <> MapObjectType.Undead Then Continue For

            undeads.Add(New NpcState With {
            .Definition = UndeadDefinition,
            .MapObject = mapObject,
            .Position = New PointF(
                mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
                mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F),
            .Health = UndeadDefinition.MaxHealth,
            .SightRange = mapObject.SightRange,
            .MeleeReach = mapObject.MeleeReach
        })

        Next

    End Sub














    Private Sub EnsureSingleHeroPlacement()

        Dim heroFound As Boolean = False
        Dim bossFound As Boolean = False

        For i As Integer = mapObjects.Count - 1 To 0 Step -1
            If mapObjects(i).ObjectType = MapObjectType.Hero Then
                If heroFound Then
                    mapObjects.RemoveAt(i)
                Else
                    heroFound = True
                End If
            ElseIf mapObjects(i).ObjectType = MapObjectType.Boss Then
                If bossFound Then
                    mapObjects.RemoveAt(i)
                Else
                    bossFound = True
                End If
            End If
        Next

    End Sub

    Private Sub SetEditorZoom(newZoom As Single)

        Dim clampedZoom As Single = Math.Max(0.25F, Math.Min(4.0F, newZoom))
        Dim centerWorld As New PointF(
            editorPan.X + ClientSize.Width / (2.0F * editorZoom),
            editorPan.Y + ClientSize.Height / (2.0F * editorZoom))

        editorZoom = clampedZoom
        editorPan = New PointF(
            centerWorld.X - ClientSize.Width / (2.0F * editorZoom),
            centerWorld.Y - ClientSize.Height / (2.0F * editorZoom))

    End Sub


    Private Sub HandleEditorMouseDown(e As MouseEventArgs)

        If e.Button = MouseButtons.Right Then

            Dim objectToRemove = MapObjectAt(ScreenToWorld(e.Location))

            If objectToRemove IsNot Nothing Then
                mapObjects.Remove(objectToRemove)

                'If objectToRemove.ObjectType = MapObjectType.Undead Then
                '    Dim removedUndead = FindUndeadForMapObject(objectToRemove)
                '    If removedUndead IsNot Nothing Then undeads.Remove(removedUndead)
                '    If selectedUndead Is removedUndead Then selectedUndead = Nothing
                'End If


                If objectToRemove.ObjectType = MapObjectType.Undead Then

                    Dim removedUndead =
                        FindUndeadForMapObject(objectToRemove)

                    If removedUndead IsNot Nothing Then

                        undeads.Remove(removedUndead)

                        If pendingUndead Is removedUndead Then

                            pendingUndead = Nothing
                            pendingAttack = False

                        End If

                    End If

                    If selectedUndead Is removedUndead Then
                        selectedUndead = Nothing
                    End If

                End If





            End If

            If selectedMapObject Is objectToRemove Then
                selectedMapObject = Nothing
            End If

            Invalidate()
            Return

        End If

        If e.Button <> MouseButtons.Left Then Return

        Dim worldPoint As PointF = ScreenToWorld(e.Location)

        ' =====================================================
        ' Boss range handles get first chance at the click
        ' =====================================================

        If showBossRanges Then

            Dim rangeHandle As BossRangeHandle

            If TryGetBossRangeHandle(worldPoint, rangeHandle) Then

                activeBossRangeHandle = rangeHandle
                isResizingMapObject = False

                Invalidate()
                Return

            End If

            Dim undeadRangeHandle As NpcRangeHandle
            If TryGetUndeadRangeHandle(worldPoint, undeadRangeHandle) Then
                activeUndeadRangeHandle = undeadRangeHandle
                isResizingMapObject = False
                Invalidate()
                Return
            End If

        End If

        ' =====================================================
        ' Toolbar buttons
        ' =====================================================

        Dim toolbarType As MapObjectType
        Dim selectedSelectionTool As Boolean

        If TryGetToolbarType(e.Location, toolbarType, selectedSelectionTool) Then

            selectionToolActive = selectedSelectionTool
            If Not selectionToolActive Then selectedMapType = toolbarType
            selectedMapObject = Nothing
            selectedUndead = Nothing

            Invalidate()
            Return

        End If

        ' =====================================================
        ' Normal editor behavior
        ' =====================================================

        Dim snappedPoint As PointF = SnapPoint(worldPoint)
        Dim existing As MapObject = MapObjectAt(worldPoint)

        If selectionToolActive Then
            selectedMapObject = existing
            selectedUndead = If(existing IsNot Nothing AndAlso existing.ObjectType = MapObjectType.Undead,
                                FindUndeadForMapObject(existing), Nothing)
            isResizingMapObject = False
            isMovingMapObject = existing IsNot Nothing
            If existing IsNot Nothing Then
                AlignMapObjectToRuntimePosition(existing)
                moveStart = worldPoint
                moveOriginalBounds = existing.Bounds
            End If
            Invalidate()
            Return
        End If

        If selectedMapType = MapObjectType.Hero OrElse
            selectedMapType = MapObjectType.Boss Then

            For i As Integer = mapObjects.Count - 1 To 0 Step -1

                If mapObjects(i).ObjectType = selectedMapType Then
                    mapObjects.RemoveAt(i)
                End If

            Next

            Dim placementObject As New MapObject With {
                .ObjectType = selectedMapType,
                .Bounds = New RectangleF(
                    snappedPoint.X,
                    snappedPoint.Y,
                    GridSize,
                    GridSize)
            }

            mapObjects.Add(placementObject)

            selectedMapObject = placementObject

            Dim placementCenter As New PointF(
            snappedPoint.X + GridSize / 2.0F,
            snappedPoint.Y + GridSize / 2.0F)

            If selectedMapType = MapObjectType.Hero Then

                heroPos = placementCenter
                heroTarget = heroPos

            Else

                bossPos = placementCenter

            End If

            resizeStart = snappedPoint
            resizeOriginalBounds = placementObject.Bounds
            isResizingMapObject = True

        ElseIf selectedMapType = MapObjectType.Undead Then
            Dim placementObject As New MapObject With {
                .ObjectType = selectedMapType,
                .Bounds = New RectangleF(
                    snappedPoint.X,
                    snappedPoint.Y,
                    GridSize,
                    GridSize)
            }

            mapObjects.Add(placementObject)
            selectedMapObject = placementObject
            'selectedUndead = New NpcState With {
            '    .Definition = UndeadDefinition,
            '    .MapObject = placementObject,
            '    .Position = New PointF(snappedPoint.X + GridSize / 2.0F, snappedPoint.Y + GridSize / 2.0F),
            '    .Health = UndeadDefinition.MaxHealth}

            'selectedUndead = New NpcState With {
            '    .Definition = UndeadDefinition,
            '    .MapObject = placementObject,
            '    .Position = New PointF(
            '        snappedPoint.X + GridSize / 2.0F,
            '        snappedPoint.Y + GridSize / 2.0F),
            '    .Health = UndeadDefinition.MaxHealth,
            '    .SightRange = UndeadDefinition.SightRange,
            '    .MeleeReach = UndeadDefinition.MeleeReach
            '}

            placementObject.SightRange = UndeadDefinition.SightRange
            placementObject.MeleeReach = UndeadDefinition.MeleeReach

            selectedUndead = New NpcState With {
                .Definition = UndeadDefinition,
                .MapObject = placementObject,
                .Position = New PointF(
                    snappedPoint.X + GridSize / 2.0F,
                    snappedPoint.Y + GridSize / 2.0F),
                .Health = UndeadDefinition.MaxHealth,
                .SightRange = placementObject.SightRange,
                .MeleeReach = placementObject.MeleeReach
            }












            undeads.Add(selectedUndead)
            resizeStart = snappedPoint
            resizeOriginalBounds = placementObject.Bounds
            isResizingMapObject = True

        ElseIf existing IsNot Nothing AndAlso
            (selectedMapType = MapObjectType.Floor OrElse
            existing.ObjectType <> MapObjectType.Floor) Then

            selectedMapObject = existing

            If existing.ObjectType = MapObjectType.Undead Then
                selectedUndead = FindUndeadForMapObject(existing)
            Else
                selectedUndead = Nothing
            End If

            resizeStart = snappedPoint
            resizeOriginalBounds = existing.Bounds
            isResizingMapObject = True

        Else

            Dim newObject As New MapObject With {
                .ObjectType = selectedMapType,
                .Bounds = New RectangleF(
                    snappedPoint.X,
                    snappedPoint.Y,
                    GridSize,
                    GridSize)
            }

            mapObjects.Add(newObject)

            selectedMapObject = newObject

            resizeStart = snappedPoint
            resizeOriginalBounds = newObject.Bounds
            isResizingMapObject = True

        End If

        Invalidate()

    End Sub

    Private Function FindUndeadForMapObject(mapObject As MapObject) As NpcState
        For Each undead In undeads
            If undead.MapObject Is mapObject Then Return undead
        Next

        Dim center As New PointF(
            mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
            mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

        For Each undead In undeads
            If DistanceSquared(undead.Position, center) < 1.0F Then Return undead
        Next

        Return Nothing
    End Function



    Private Function TryGetToolbarType(
    point As Point,
    ByRef objectType As MapObjectType,
    ByRef isSelectionTool As Boolean) As Boolean

        Dim selectionButton As Rectangle = GetToolbarButtonBounds(0)
        If selectionButton.Contains(point) Then
            isSelectionTool = True
            objectType = MapObjectType.Wall
            Return True
        End If

        Dim count As Integer = [Enum].GetValues(GetType(MapObjectType)).Length

        For i As Integer = 0 To count - 1

            Dim button As Rectangle = GetToolbarButtonBounds(i + 1)

            If button.Contains(point) Then

                objectType = CType(i, MapObjectType)
                isSelectionTool = False

                Return True

            End If

        Next

        Return False

    End Function

    Private Function GetToolbarButtonBounds(index As Integer) As Rectangle
        Return New Rectangle(18 + index * 135, 80, 125, 32)
    End Function



    Private Sub HandleBossClick()
        pendingUndead = Nothing

        Dim dx As Single =
        bossPos.X - heroPos.X

        Dim dy As Single =
        bossPos.Y - heroPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        If distance <= CombatDistance Then

            AttackBoss()

        Else

            If Not pendingAttack Then
                pendingAttack = True
            End If
        End If

    End Sub

    Private Sub UpdateCombat()

        If Not pendingAttack Then Return

        If pendingUndead IsNot Nothing Then
            UpdateUndeadCombat()
            Return
        End If

        If bossHealth <= 0 Then

            pendingAttack = False
            Return

        End If

        Dim dx As Single =
        bossPos.X - heroPos.X

        Dim dy As Single =
        bossPos.Y - heroPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        ' If the hero is too far from the boss, move them closer to the boss to attack
        If distance > CombatDistance + 2 Then

            Dim nx As Single = dx / distance
            Dim ny As Single = dy / distance

            heroTarget = New PointF(
            bossPos.X - nx * CombatDistance,
            bossPos.Y - ny * CombatDistance)

            Return

        End If

        AttackBoss()

        heroTarget = heroPos
        pendingAttack = False

    End Sub














    'Private Function FindUndeadAt(worldPoint As PointF) As NpcState
    '    For i As Integer = undeads.Count - 1 To 0 Step -1
    '        Dim undead = undeads(i)
    '        If DistanceSquared(undead.Position, worldPoint) <= undead.Definition.Radius * undead.Definition.Radius Then Return undead
    '    Next
    '    Return Nothing
    'End Function

    Private Function FindUndeadAt(worldPoint As PointF) As NpcState

        For i As Integer = undeads.Count - 1 To 0 Step -1

            Dim undead = undeads(i)

            If undead.Health <= 0 Then
                Continue For
            End If

            If DistanceSquared(
            undead.Position,
            worldPoint) <=
            undead.Definition.Radius *
            undead.Definition.Radius Then

                Return undead

            End If

        Next

        Return Nothing

    End Function





    Private Sub ResolveBossUndeadCollisions()

        For Each undead In undeads

            If undead.Health <= 0 Then Continue For

            Dim dx As Single =
            bossPos.X - undead.Position.X

            Dim dy As Single =
            bossPos.Y - undead.Position.Y

            Dim distance As Single =
            CSng(Math.Sqrt(dx * dx + dy * dy))

            Dim minimumDistance As Single =
            BossRadius +
            undead.Definition.Radius

            If distance >= minimumDistance Then
                Continue For
            End If

            If distance <= 0 Then

                bossPos.X += minimumDistance

            Else

                Dim pushOut As Single =
                minimumDistance - distance

                bossPos.X += dx / distance * pushOut
                bossPos.Y += dy / distance * pushOut

            End If

        Next

    End Sub


    Private Sub SyncUndeadMapObject(undead As NpcState)

        undead.MapObject.Bounds = New RectangleF(
        undead.Position.X - undead.MapObject.Bounds.Width / 2.0F,
        undead.Position.Y - undead.MapObject.Bounds.Height / 2.0F,
        undead.MapObject.Bounds.Width,
        undead.MapObject.Bounds.Height)

    End Sub


















    Private Sub HandleUndeadClick(undead As NpcState)
        pendingUndead = undead
        pendingAttack = True
        UpdateUndeadCombat()
    End Sub

    Private Sub UpdateUndeadCombat()
        If pendingUndead Is Nothing OrElse pendingUndead.Health <= 0 Then
            pendingUndead = Nothing
            pendingAttack = False
            Return
        End If

        Dim dx As Single = pendingUndead.Position.X - heroPos.X
        Dim dy As Single = pendingUndead.Position.Y - heroPos.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
        Dim reach As Single = HeroRadius + pendingUndead.Definition.Radius + HeroAttackRange

        If distance > reach Then
            If distance > 0 Then
                heroTarget = New PointF(
                    pendingUndead.Position.X - dx / distance * reach,
                    pendingUndead.Position.Y - dy / distance * reach)
            End If
            Return
        End If

        AttackUndead(pendingUndead)
        pendingUndead = Nothing
        heroTarget = heroPos
        pendingAttack = False
    End Sub


















    'Private Sub UpdateUndeadAI(dt As Double)
    '    If heroHealth <= 0 Then Return

    '    For Each undead In undeads
    '        If undead.Health <= 0 Then Continue For

    '        Dim dx As Single = heroPos.X - undead.Position.X
    '        Dim dy As Single = heroPos.Y - undead.Position.Y
    '        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))

    '        If Not undead.Active Then
    '            If distance > undead.SightRange Then Continue For
    '            undead.Active = True
    '        End If

    '        If distance > undead.Definition.MeleeReach + HeroRadius + undead.Definition.Radius AndAlso distance > 0 Then
    '            MoveUndead(undead,
    '                       dx / distance * undead.Definition.MoveSpeed * CSng(dt),
    '                       dy / distance * undead.Definition.MoveSpeed * CSng(dt))
    '        End If

    '        If undead.AttackTimer > 0 Then undead.AttackTimer -= dt
    '        If distance <= undead.Definition.MeleeReach + HeroRadius + undead.Definition.Radius AndAlso undead.AttackTimer <= 0 Then
    '            undead.AttackTimer = undead.Definition.MeleeCooldown
    '            AttackHeroFromUndead(undead)
    '        End If

    '        If undead.FlashTimer > 0 Then undead.FlashTimer -= dt
    '        If undead.HealthBarTimer > 0 Then undead.HealthBarTimer -= dt
    '    Next

    '    ResolveUndeadNpcCollisions()
    'End Sub




    Private Sub UpdateUndeadAI(dt As Double)

        If heroHealth <= 0 Then Return

        For Each undead In undeads

            If undead.Health <= 0 Then Continue For

            Dim dx As Single =
            heroPos.X - undead.Position.X

            Dim dy As Single =
            heroPos.Y - undead.Position.Y

            Dim distance As Single =
            CSng(Math.Sqrt(dx * dx + dy * dy))

            'Const UndeadLeashDistance As Single = 5000.0F

            If undead.Active AndAlso
           distance > UndeadLeashDistance Then

                undead.Active = False
                undead.AttackTimer = 0

                Continue For

            End If

            If Not undead.Active Then

                If distance > undead.SightRange Then
                    Continue For
                End If

                undead.Active = True

            End If

            If distance >
           undead.MeleeReach +
           HeroRadius +
           undead.Definition.Radius AndAlso
           distance > 0 Then

                MoveUndead(
                undead,
                dx / distance * undead.Definition.MoveSpeed * CSng(dt),
                dy / distance * undead.Definition.MoveSpeed * CSng(dt))

            End If

            If undead.AttackTimer > 0 Then
                undead.AttackTimer -= dt
            End If

            If distance <=
           undead.MeleeReach +
           HeroRadius +
           undead.Definition.Radius AndAlso
           undead.AttackTimer <= 0 Then

                undead.AttackTimer =
                undead.Definition.MeleeCooldown

                AttackHeroFromUndead(undead)

            End If

            If undead.FlashTimer > 0 Then
                undead.FlashTimer -= dt
            End If

            If undead.HealthBarTimer > 0 Then
                undead.HealthBarTimer -= dt
            End If

        Next

        ResolveUndeadNpcCollisions()

    End Sub



































    'Private Sub MoveUndead(undead As NpcState, moveX As Single, moveY As Single)
    '    Dim distance As Single = CSng(Math.Sqrt(moveX * moveX + moveY * moveY))
    '    Dim steps As Integer = Math.Max(1, CInt(Math.Ceiling(distance / 4.0F)))
    '    Dim stepX As Single = moveX / steps
    '    Dim stepY As Single = moveY / steps

    '    For i As Integer = 1 To steps
    '        undead.Position = New PointF(undead.Position.X + stepX, undead.Position.Y)
    '        ResolveUndeadMapObjectCollisions(undead)

    '        undead.Position = New PointF(undead.Position.X, undead.Position.Y + stepY)
    '        ResolveUndeadMapObjectCollisions(undead)
    '    Next
    'End Sub


    Private Sub MoveUndead(
    undead As NpcState,
    moveX As Single,
    moveY As Single)

        Dim distance As Single =
        CSng(Math.Sqrt(moveX * moveX + moveY * moveY))

        Dim steps As Integer =
        Math.Max(
            1,
            CInt(Math.Ceiling(distance / 4.0F)))

        Dim stepX As Single = moveX / steps
        Dim stepY As Single = moveY / steps

        For i As Integer = 1 To steps

            undead.Position =
            New PointF(
                undead.Position.X + stepX,
                undead.Position.Y)

            ResolveUndeadMapObjectCollisions(undead)

            undead.Position =
            New PointF(
                undead.Position.X,
                undead.Position.Y + stepY)

            ResolveUndeadMapObjectCollisions(undead)

        Next

        SyncUndeadMapObject(undead)

    End Sub

















    Private Sub ResolveUndeadNpcCollisions()
        For firstIndex As Integer = 0 To undeads.Count - 1
            Dim first = undeads(firstIndex)
            If first.Health <= 0 Then Continue For

            For secondIndex As Integer = firstIndex + 1 To undeads.Count - 1
                Dim second = undeads(secondIndex)
                If second.Health <= 0 Then Continue For

                ResolveUndeadPairCollision(first, second)
            Next

            If BossPlaced AndAlso bossHealth > 0 Then
                Dim dx As Single = first.Position.X - bossPos.X
                Dim dy As Single = first.Position.Y - bossPos.Y
                Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
                Dim minimumDistance As Single = first.Definition.Radius + BossRadius

                If distance < minimumDistance Then
                    If distance <= 0 Then
                        Dim bossSafePosition As New PointF(bossPos.X + minimumDistance, bossPos.Y)
                        If CanUndeadOccupyPosition(first, bossSafePosition) Then
                            first.Position = bossSafePosition
                        End If
                    Else
                        Dim pushOut As Single = minimumDistance - distance
                        Dim bossSafePosition As New PointF(
                            first.Position.X + dx / distance * pushOut,
                            first.Position.Y + dy / distance * pushOut)
                        If CanUndeadOccupyPosition(first, bossSafePosition) Then
                            first.Position = bossSafePosition
                        End If
                    End If
                End If
            End If
        Next
    End Sub

    Private Sub ResolveUndeadPairCollision(first As NpcState, second As NpcState)
        Dim dx As Single = first.Position.X - second.Position.X
        Dim dy As Single = first.Position.Y - second.Position.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
        Dim minimumDistance As Single = first.Definition.Radius + second.Definition.Radius

        If distance >= minimumDistance Then Return

        If distance <= 0 Then
            Dim firstSeparatedPosition As New PointF(first.Position.X - minimumDistance / 2.0F, first.Position.Y)
            Dim secondSeparatedPosition As New PointF(second.Position.X + minimumDistance / 2.0F, second.Position.Y)
            If CanUndeadOccupyPosition(first, firstSeparatedPosition) Then first.Position = firstSeparatedPosition
            If CanUndeadOccupyPosition(second, secondSeparatedPosition) Then second.Position = secondSeparatedPosition
            Return
        End If

        Dim pushOut As Single = (minimumDistance - distance) / 2.0F
        Dim nx As Single = dx / distance
        Dim ny As Single = dy / distance

        Dim firstSafePosition As New PointF(
            first.Position.X + nx * pushOut,
            first.Position.Y + ny * pushOut)
        Dim secondSafePosition As New PointF(
            second.Position.X - nx * pushOut,
            second.Position.Y - ny * pushOut)
        If CanUndeadOccupyPosition(first, firstSafePosition) Then first.Position = firstSafePosition
        If CanUndeadOccupyPosition(second, secondSafePosition) Then second.Position = secondSafePosition
    End Sub

    Private Function CanUndeadOccupyPosition(undead As NpcState, position As PointF) As Boolean
        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Floor OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then Continue For

            Dim expanded As New RectangleF(
                mapObject.Bounds.X - undead.Definition.Radius,
                mapObject.Bounds.Y - undead.Definition.Radius,
                mapObject.Bounds.Width + undead.Definition.Radius * 2,
                mapObject.Bounds.Height + undead.Definition.Radius * 2)

            If expanded.Contains(position) Then Return False
        Next

        Return True
    End Function

    Private Sub AttackHeroFromUndead(undead As NpcState)
        If heroHealth <= 0 Then Return
        heroHealth = Math.Max(0, heroHealth - undead.Definition.MeleeDamage)
        heroFlashTimer = 0.15
        damageTexts.Add(New DamageText With {
            .X = heroPos.X - 10,
            .Y = heroPos.Y - 30,
            .Value = undead.Definition.MeleeDamage,
            .Lifetime = 1.0})

        Dim dx As Single = heroPos.X - undead.Position.X
        Dim dy As Single = heroPos.Y - undead.Position.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
        If distance > 0 Then
            Dim directionX As Single = dx / distance
            Dim directionY As Single = dy / distance

            If CanApplyUndeadKnockback(directionX, directionY) Then
                heroKnockbackVelocity = New PointF(directionX * HeroKnockbackSpeed * 0.5F,
                                                   directionY * HeroKnockbackSpeed * 0.5F)
            Else
                heroKnockbackVelocity = PointF.Empty
            End If
        End If
    End Sub

    Private Sub AlignMapObjectToRuntimePosition(mapObject As MapObject)
        Dim center As PointF

        If mapObject.ObjectType = MapObjectType.Hero Then
            center = heroPos
        ElseIf mapObject.ObjectType = MapObjectType.Boss Then
            center = bossPos
        ElseIf mapObject.ObjectType = MapObjectType.Undead Then
            Dim undead = FindUndeadForMapObject(mapObject)
            If undead Is Nothing Then Return
            center = undead.Position
        Else
            Return
        End If

        mapObject.Bounds = New RectangleF(
            center.X - mapObject.Bounds.Width / 2.0F,
            center.Y - mapObject.Bounds.Height / 2.0F,
            mapObject.Bounds.Width,
            mapObject.Bounds.Height)
    End Sub

    Private Function CanApplyUndeadKnockback(directionX As Single, directionY As Single) As Boolean
        Dim knockbackDistance As Single = HeroKnockbackSpeed * 0.5F / HeroKnockbackFriction
        Dim steps As Integer = Math.Max(1, CInt(Math.Ceiling(knockbackDistance / 4.0F)))

        For i As Integer = 1 To steps
            Dim testPosition As New PointF(
                heroPos.X + directionX * knockbackDistance * i / steps,
                heroPos.Y + directionY * knockbackDistance * i / steps)

            For Each mapObject In mapObjects
                If mapObject.ObjectType = MapObjectType.Floor OrElse
                   mapObject.ObjectType = MapObjectType.Hero OrElse
                   mapObject.ObjectType = MapObjectType.Boss OrElse
                   mapObject.ObjectType = MapObjectType.Undead OrElse
                   mapObject.ObjectType = MapObjectType.Light OrElse
                   mapObject.ObjectType = MapObjectType.HealthPotion Then Continue For

                Dim expanded As New RectangleF(
                    mapObject.Bounds.X - HeroRadius,
                    mapObject.Bounds.Y - HeroRadius,
                    mapObject.Bounds.Width + HeroRadius * 2,
                    mapObject.Bounds.Height + HeroRadius * 2)

                If expanded.Contains(testPosition) Then Return False
            Next
        Next

        Return True
    End Function

    Private Sub ResolveUndeadMapObjectCollisions(undead As NpcState)
        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Floor OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then Continue For

            Dim expanded As New RectangleF(
                mapObject.Bounds.X - undead.Definition.Radius,
                mapObject.Bounds.Y - undead.Definition.Radius,
                mapObject.Bounds.Width + undead.Definition.Radius * 2,
                mapObject.Bounds.Height + undead.Definition.Radius * 2)
            If Not expanded.Contains(undead.Position) Then Continue For

            Dim pushLeft As Single = undead.Position.X - expanded.Left
            Dim pushRight As Single = expanded.Right - undead.Position.X
            Dim pushTop As Single = undead.Position.Y - expanded.Top
            Dim pushBottom As Single = expanded.Bottom - undead.Position.Y
            Dim smallestPush As Single = Math.Min(Math.Min(pushLeft, pushRight), Math.Min(pushTop, pushBottom))
            If smallestPush = pushLeft Then
                undead.Position = New PointF(expanded.Left, undead.Position.Y)
            ElseIf smallestPush = pushRight Then
                undead.Position = New PointF(expanded.Right, undead.Position.Y)
            ElseIf smallestPush = pushTop Then
                undead.Position = New PointF(undead.Position.X, expanded.Top)
            Else
                undead.Position = New PointF(undead.Position.X, expanded.Bottom)
            End If
        Next
    End Sub

    Private Sub AttackUndead(undead As NpcState)
        If attackCooldown > 0 Then Return
        attackCooldown = AttackCooldownDuration
        heroAttackAnim = 0.15

        Dim dx As Single = undead.Position.X - heroPos.X
        Dim dy As Single = undead.Position.Y - heroPos.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
        If distance > 0 Then
            heroPos.X += dx / distance * 5
            heroPos.Y += dy / distance * 5
        End If

        Dim damage As Integer = rand.Next(8, 16)
        undead.Health = Math.Max(0, undead.Health - damage)
        undead.FlashTimer = 0.15
        undead.HealthBarTimer = 2.0
        damageTexts.Add(New DamageText With {
            .X = undead.Position.X,
            .Y = undead.Position.Y - undead.Definition.Radius - 10,
            .Value = damage,
            .Lifetime = 1.0})
    End Sub

    Private Sub UpdateHeroMovement(dt As Double)

        Dim dx As Single =
        heroTarget.X - heroPos.X

        Dim dy As Single =
        heroTarget.Y - heroPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        Dim moveDistance As Single =
        HeroSpeed * CSng(dt)

        If distance > 0 Then

            Dim actualMoveDistance As Single = Math.Min(moveDistance, distance)
            Dim moveX As Single = dx / distance * actualMoveDistance
            Dim moveY As Single = dy / distance * actualMoveDistance
            Dim steps As Integer = Math.Max(1, CInt(Math.Ceiling(actualMoveDistance / 4.0F)))
            Dim stepX As Single = moveX / steps
            Dim stepY As Single = moveY / steps

            For i As Integer = 1 To steps
                heroPos.X += stepX
                heroPos.Y += stepY
                ResolveMapObjectCollisions()
            Next

        End If

        MoveHeroKnockback(dt)

        ResolveBossCollision()
        ResolveUndeadCollisions()

        ResolveMapObjectCollisions()   ' <-- PUT THIS BACK

    End Sub

    Private Sub ResolveUndeadCollisions()
        For Each undead In undeads
            If undead.Health <= 0 Then Continue For

            Dim dx As Single = heroPos.X - undead.Position.X
            Dim dy As Single = heroPos.Y - undead.Position.Y
            Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))
            Dim minimumDistance As Single = HeroRadius + undead.Definition.Radius

            If distance <= 0 Then
                Dim safePosition As New PointF(heroPos.X, heroPos.Y + minimumDistance)
                If CanHeroOccupyPosition(safePosition) Then heroPos = safePosition
            ElseIf distance < minimumDistance Then
                Dim pushOut As Single = minimumDistance - distance
                Dim safePosition As New PointF(
                    heroPos.X + dx / distance * pushOut,
                    heroPos.Y + dy / distance * pushOut)
                If CanHeroOccupyPosition(safePosition) Then heroPos = safePosition
            End If
        Next
    End Sub


    Private Sub UpdatePotionPickups()

        For i As Integer = mapObjects.Count - 1 To 0 Step -1

            Dim obj = mapObjects(i)

            If obj.ObjectType <> MapObjectType.HealthPotion Then
                Continue For
            End If

            Dim center As New PointF(
            obj.Bounds.X + obj.Bounds.Width / 2.0F,
            obj.Bounds.Y + obj.Bounds.Height / 2.0F)

            Dim dx As Single = center.X - heroPos.X
            Dim dy As Single = center.Y - heroPos.Y

            Dim distance As Single =
            CSng(Math.Sqrt(dx * dx + dy * dy))

            If distance <= HeroRadius + 16 Then

                heroPotionCount =
                Math.Min(
                    MaxPotions,
                    heroPotionCount + 1)

                mapObjects.RemoveAt(i)

                damageTexts.Add(New DamageText With {
                .X = heroPos.X,
                .Y = heroPos.Y - 40,
                .Value = PotionHealAmount,
                .Lifetime = 1.0
            })

            End If

        Next

    End Sub

    Private Sub MoveHeroKnockback(dt As Double)

        If heroKnockbackVelocity.X = 0 AndAlso
       heroKnockbackVelocity.Y = 0 Then

            ResolveMapObjectCollisions()
            Return

        End If

        Dim moveX As Single =
        heroKnockbackVelocity.X * CSng(dt)

        Dim moveY As Single =
        heroKnockbackVelocity.Y * CSng(dt)

        Dim distance As Single =
        CSng(Math.Sqrt(moveX * moveX + moveY * moveY))

        Dim steps As Integer =
        Math.Max(1, CInt(Math.Ceiling(distance / 4.0F)))

        Dim stepX As Single = moveX / steps
        Dim stepY As Single = moveY / steps

        For i As Integer = 1 To steps

            heroPos.X += stepX

            Dim hitX As Boolean =
            ResolveHeroCollisionX()

            heroPos.Y += stepY

            Dim hitY As Boolean =
            ResolveHeroCollisionY()

            If hitX OrElse hitY Then

                HandleWallImpact(hitX, hitY)

                Exit For

            End If

        Next

        Dim damping As Single =
        Math.Max(
            0.0F,
            1.0F - HeroKnockbackFriction * CSng(dt))

        heroKnockbackVelocity.X *= damping
        heroKnockbackVelocity.Y *= damping

        If Math.Abs(heroKnockbackVelocity.X) < 5 Then
            heroKnockbackVelocity.X = 0
        End If

        If Math.Abs(heroKnockbackVelocity.Y) < 5 Then
            heroKnockbackVelocity.Y = 0
        End If

    End Sub


    Private Sub HandleWallImpact(
    hitX As Boolean,
    hitY As Boolean)

        If Not hitX AndAlso Not hitY Then Return

        Dim impactSpeed As Single =
        CSng(Math.Sqrt(
            heroKnockbackVelocity.X * heroKnockbackVelocity.X +
            heroKnockbackVelocity.Y * heroKnockbackVelocity.Y))

        If hitX AndAlso hitY Then

            If impactSpeed >= MinimumWallImpactSpeed Then
                ApplyWallImpactDamage(impactSpeed)
            End If

            heroKnockbackVelocity = PointF.Empty

            Return

        End If

        If hitX Then

            If Math.Abs(heroKnockbackVelocity.X) >= MinimumWallImpactSpeed Then
                ApplyWallImpactDamage(Math.Abs(heroKnockbackVelocity.X))
            End If

            heroKnockbackVelocity.X = 0

        End If

        If hitY Then

            If Math.Abs(heroKnockbackVelocity.Y) >= MinimumWallImpactSpeed Then
                ApplyWallImpactDamage(Math.Abs(heroKnockbackVelocity.Y))
            End If

            heroKnockbackVelocity.Y = 0

        End If

    End Sub

    Private Sub ApplyWallImpactDamage(
    impactSpeed As Single)

        If wallImpactCooldown > 0 Then Return

        wallImpactCooldown = 0.25

        Dim damage As Integer =
        Math.Max(
            1,
            CInt(impactSpeed * WallImpactDamageMultiplier))

        heroHealth -= damage

        heroFlashTimer = 0.15

        damageTexts.Add(New DamageText With {
        .X = heroPos.X,
        .Y = heroPos.Y - 40,
        .Value = damage,
        .Lifetime = 1.0
    })

        audio.PlayHeroHitSound()

        If heroHealth < 0 Then
            heroHealth = 0
        End If

    End Sub


    Private Function ResolveHeroCollisionX() As Boolean

        Dim collided As Boolean = False

        For Each mapObject In mapObjects

            If mapObject.ObjectType = MapObjectType.Floor OrElse
           mapObject.ObjectType = MapObjectType.Hero OrElse
           mapObject.ObjectType = MapObjectType.Boss OrElse
           mapObject.ObjectType = MapObjectType.Undead OrElse
           mapObject.ObjectType = MapObjectType.Light OrElse
           mapObject.ObjectType = MapObjectType.HealthPotion Then

                Continue For

            End If

            Dim expanded As New RectangleF(
            mapObject.Bounds.X - HeroRadius,
            mapObject.Bounds.Y - HeroRadius,
            mapObject.Bounds.Width + HeroRadius * 2,
            mapObject.Bounds.Height + HeroRadius * 2)

            If Not expanded.Contains(heroPos) Then Continue For

            collided = True

            If heroKnockbackVelocity.X > 0 Then
                heroPos.X = expanded.Left
            Else
                heroPos.X = expanded.Right
            End If

        Next

        Return collided

    End Function

    Private Function ResolveHeroCollisionY() As Boolean

        Dim collided As Boolean = False

        For Each mapObject In mapObjects

            If mapObject.ObjectType = MapObjectType.Floor OrElse
           mapObject.ObjectType = MapObjectType.Hero OrElse
           mapObject.ObjectType = MapObjectType.Boss OrElse
           mapObject.ObjectType = MapObjectType.Undead OrElse
           mapObject.ObjectType = MapObjectType.Light OrElse
           mapObject.ObjectType = MapObjectType.HealthPotion Then

                Continue For

            End If

            Dim expanded As New RectangleF(
            mapObject.Bounds.X - HeroRadius,
            mapObject.Bounds.Y - HeroRadius,
            mapObject.Bounds.Width + HeroRadius * 2,
            mapObject.Bounds.Height + HeroRadius * 2)

            If Not expanded.Contains(heroPos) Then Continue For

            collided = True

            If heroKnockbackVelocity.Y > 0 Then
                heroPos.Y = expanded.Top
            Else
                heroPos.Y = expanded.Bottom
            End If

        Next

        Return collided

    End Function


    Private Sub ResolveBossCollision()

        If Not BossPlaced Then Return

        Dim dx As Single =
        heroPos.X - bossPos.X

        Dim dy As Single =
        heroPos.Y - bossPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        Dim minimumDistance As Single =
        HeroRadius + BossRadius

        If distance <= 0 Then

            Dim safePosition As New PointF(heroPos.X, heroPos.Y + minimumDistance)
            If CanHeroOccupyPosition(safePosition) Then heroPos = safePosition

            Return

        End If

        If distance < minimumDistance Then

            Dim pushOut As Single =
            minimumDistance - distance

            Dim nx As Single = dx / distance
            Dim ny As Single = dy / distance

            Dim safePosition As New PointF(
                heroPos.X + nx * pushOut,
                heroPos.Y + ny * pushOut)
            If CanHeroOccupyPosition(safePosition) Then heroPos = safePosition

        End If

    End Sub

    Private Function CanHeroOccupyPosition(position As PointF) As Boolean
        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Floor OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then Continue For

            If mapObject.ObjectType = MapObjectType.Column Then
                Dim centerX As Single = mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F
                Dim centerY As Single = mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F
                Dim radiusX As Single = mapObject.Bounds.Width / 2.0F + HeroRadius
                Dim radiusY As Single = mapObject.Bounds.Height / 2.0F + HeroRadius
                Dim normalizedX As Single = (position.X - centerX) / radiusX
                Dim normalizedY As Single = (position.Y - centerY) / radiusY
                If normalizedX * normalizedX + normalizedY * normalizedY <= 1.0F Then Return False
            Else
                Dim expanded As New RectangleF(
                    mapObject.Bounds.X - HeroRadius,
                    mapObject.Bounds.Y - HeroRadius,
                    mapObject.Bounds.Width + HeroRadius * 2,
                    mapObject.Bounds.Height + HeroRadius * 2)
                If expanded.Contains(position) Then Return False
            End If
        Next

        Return True
    End Function


    Private Sub UpdateBossAI(dt As Double)

        If Not BossPlaced OrElse bossHealth <= 0 OrElse heroHealth <= 0 Then Return

        Dim dx As Single = heroPos.X - bossPos.X
        Dim dy As Single = heroPos.Y - bossPos.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))

        If Not bossActive Then
            If distance > bossSightRange Then Return

            bossActive = True
        End If

        If distance > 0 Then
            Dim moveDirectionX As Single
            Dim moveDirectionY As Single

            ' Determine movement direction based on distance
            If distance > bossFireballRange Then
                ' Move towards the hero if outside fireball range
                moveDirectionX = dx / distance
                moveDirectionY = dy / distance
            ElseIf distance < bossPreferredDistance Then
                ' Move away from the hero if too close
                moveDirectionX = -dx / distance
                moveDirectionY = -dy / distance
            Else
                ' Stay in place if within preferred distance
                moveDirectionX = 0
                moveDirectionY = 0
            End If

            bossPos.X += moveDirectionX * BossMoveSpeed * CSng(dt)
            bossPos.Y += moveDirectionY * BossMoveSpeed * CSng(dt)

            ResolveBossMapObjectCollisions()
            ResolveBossUndeadCollisions()
        End If

        If distance <= bossFireballRange AndAlso distance > 0 Then
            bossAttackTimer += dt
        Else
            bossAttackTimer = 0
        End If

        If bossAttackTimer >= BossAttackInterval Then

            bossAttackTimer = 0

            LaunchFireball()

        End If

        If bossMeleeTimer > 0 Then
            bossMeleeTimer -= dt
        End If

        TryBossMeleeAttack()

    End Sub

    Private Sub TryBossMeleeAttack()

        If bossMeleeTimer > 0 OrElse heroHealth <= 0 Then Return

        Dim dx As Single = heroPos.X - bossPos.X
        Dim dy As Single = heroPos.Y - bossPos.Y
        Dim distance As Single = CSng(Math.Sqrt(dx * dx + dy * dy))


        If distance > BossMeleeDisplayRange Then Return


        bossMeleeTimer = BossMeleeCooldown

        heroHealth -= BossMeleeDamage
        heroFlashTimer = 0.15

        damageTexts.Add(New DamageText With {
            .X = heroPos.X - 10,
            .Y = heroPos.Y - 30,
            .Value = BossMeleeDamage,
            .Lifetime = 1.0
        })


        If distance > 0 Then

            heroKnockbackVelocity = New PointF(
        dx / distance * HeroKnockbackSpeed,
        dy / distance * HeroKnockbackSpeed)

        Else

            heroKnockbackVelocity = New PointF(
        0,
        HeroKnockbackSpeed)

        End If

        heroTarget = heroPos


        If heroHealth < 0 Then
            heroHealth = 0
        End If

    End Sub



    Private Sub ResolveBossMapObjectCollisions()

        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Floor OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then


                Continue For
            End If

            If mapObject.ObjectType = MapObjectType.Column Then
                ResolveBossColumnCollision(mapObject.Bounds)
                Continue For
            End If

            Dim expanded As New RectangleF(
                mapObject.Bounds.X - BossRadius,
                mapObject.Bounds.Y - BossRadius,
                mapObject.Bounds.Width + BossRadius * 2,
                mapObject.Bounds.Height + BossRadius * 2)

            If Not expanded.Contains(bossPos) Then Continue For

            Dim pushLeft As Single = bossPos.X - expanded.Left
            Dim pushRight As Single = expanded.Right - bossPos.X
            Dim pushTop As Single = bossPos.Y - expanded.Top
            Dim pushBottom As Single = expanded.Bottom - bossPos.Y
            Dim smallestPush As Single = Math.Min(Math.Min(pushLeft, pushRight), Math.Min(pushTop, pushBottom))

            If smallestPush = pushLeft Then
                bossPos.X = expanded.Left
            ElseIf smallestPush = pushRight Then
                bossPos.X = expanded.Right
            ElseIf smallestPush = pushTop Then
                bossPos.Y = expanded.Top
            Else
                bossPos.Y = expanded.Bottom
            End If
        Next

    End Sub


    Private Sub LaunchFireball()

        Dim dx As Single =
        heroPos.X - bossPos.X

        Dim dy As Single =
        heroPos.Y - bossPos.Y

        Dim distance As Single =
        CSng(Math.Sqrt(dx * dx + dy * dy))

        If distance <= 0 Then Return

        fireballs.Add(
        New Fireball With {
            .Position = bossPos,
            .Velocity = New PointF(
                dx / distance * FireballSpeed,
                dy / distance * FireballSpeed)
        })

        ' audioPlayer.Play("fireball.wav")
        audio.PlayFireballSound()


    End Sub

    Private Sub ResolveBossColumnCollision(bounds As RectangleF)

        Dim centerX As Single = bounds.X + bounds.Width / 2.0F
        Dim centerY As Single = bounds.Y + bounds.Height / 2.0F
        Dim radiusX As Single = Math.Max(1.0F, bounds.Width / 2.0F + BossRadius)
        Dim radiusY As Single = Math.Max(1.0F, bounds.Height / 2.0F + BossRadius)
        Dim normalizedX As Single = (bossPos.X - centerX) / radiusX
        Dim normalizedY As Single = (bossPos.Y - centerY) / radiusY
        Dim distanceSquared As Single = normalizedX * normalizedX + normalizedY * normalizedY

        If distanceSquared > 1.0F Then Return

        If distanceSquared < 0.0001F Then
            bossPos.Y = centerY - radiusY
            Return
        End If

        Dim scale As Single = CSng(1.0 / Math.Sqrt(distanceSquared))
        bossPos.X = centerX + normalizedX * radiusX * scale
        bossPos.Y = centerY + normalizedY * radiusY * scale

    End Sub


    Private Sub UpdateFireballs(dt As Double)

        For i As Integer =
        fireballs.Count - 1 To 0 Step -1

            Dim fireball = fireballs(i)

            fireball.Position = New PointF(
            fireball.Position.X +
            fireball.Velocity.X *
            CSng(dt),
            fireball.Position.Y +
            fireball.Velocity.Y *
            CSng(dt))

            If HitHero(fireball) Then

                audio.PlayHeroHitSound()

                heroHealth -= FireballDamage
                heroFlashTimer = 0.15

                damageTexts.Add(New DamageText With {
                    .X = heroPos.X - 10,
                    .Y = heroPos.Y - 30,
                    .Value = FireballDamage,
                    .Lifetime = 1.0
                })

                If heroHealth < 0 Then
                    heroHealth = 0
                End If

                fireballs.RemoveAt(i)

                Continue For

            End If

            ' Fireball cleanup 
            Dim dx As Single =
                fireball.Position.X - bossPos.X

            Dim dy As Single =
                fireball.Position.Y - bossPos.Y

            Dim distance As Single =
                CSng(Math.Sqrt(dx * dx + dy * dy))

            If distance <= 0 Then Continue For

            If distance > bossFireballRange Then

                fireballs.RemoveAt(i)

            End If


        Next


    End Sub

    Private Function HitHero(
    fireball As Fireball) As Boolean

        Dim dx =
        fireball.Position.X - heroPos.X

        Dim dy =
        fireball.Position.Y - heroPos.Y

        Dim distance =
        Math.Sqrt(dx * dx + dy * dy)

        Return distance < 30

    End Function


    Private Sub AttackBoss()

        If attackCooldown > 0 Then Return
        attackCooldown = AttackCooldownDuration

        ' lunge toward the boss
        Dim dx As Single =
            bossPos.X - heroPos.X

        Dim dy As Single =
            bossPos.Y - heroPos.Y

        Dim dist As Single =
            CSng(Math.Sqrt(dx * dx + dy * dy))

        If dist > 0 Then

            heroPos.X += dx / dist * 5
            heroPos.Y += dy / dist * 5

        End If


        heroAttackAnim = 0.15



        Dim damage As Integer =
            rand.Next(8, 16)

        bossHealth -= damage

        If bossHealth < 0 Then
            bossHealth = 0
        End If

        heroAttackAnim = 0.15

        bossFlashTimer = 0.15
        bossHealthBarTimer = 2.0

        damageTexts.Add(
            New DamageText With {
                .X = bossPos.X,
                .Y = bossPos.Y - 40,
                .Value = damage,
                .Lifetime = 1.0
            })

        ' audioPlayer.Play("SwordHit.wav")

    End Sub

    Private ReadOnly Property BossBounds As RectangleF
        Get

            Return New RectangleF(
                bossPos.X - BossRadius,
                bossPos.Y - BossRadius,
                BossRadius * 2,
                BossRadius * 2)

        End Get
    End Property

    Protected Overrides Sub OnPaint(
        e As PaintEventArgs)

        MyBase.OnPaint(e)

        Dim g = e.Graphics

        g.SmoothingMode = SmoothingMode.HighQuality
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAlias
        g.InterpolationMode = InterpolationMode.HighQualityBicubic
        g.CompositingQuality = CompositingQuality.AssumeLinear
        g.PixelOffsetMode = PixelOffsetMode.HighQuality

        Dim view = ViewportOffset

        If mapEditorActive Then
            g.Transform = New Matrix(
                editorZoom,
                0,
                0,
                editorZoom,
                -view.X * editorZoom,
                -view.Y * editorZoom)
        Else
            g.TranslateTransform(-view.X, -view.Y)
        End If

        DrawBackground(g)

        If mapEditorActive Then

            DrawEditorGrid(g, view)

            DrawMapObjects(g)

            DrawUndeads(g)
            DrawBoss(g)

            DrawHero(g)

            DrawBossRange(g)
            DrawUndeadRanges(g)

            g.ResetTransform()

            DrawEditorOverlay(g)

            Return

        End If

        DrawMapObjects(g)

        DrawCombatIndicator(g)

        DrawUndeads(g)
        DrawBoss(g)

        DrawBossRange(g)
        DrawUndeadRanges(g)

        DrawBossHealthBar(g)
        DrawUndeadHealthBars(g)

        DrawHeroLight(g)

        DrawHero(g)

        DrawHeroCollisionRing(g)

        DrawFireballs(g)


        DrawDamageNumbers(g)


        DrawMoveTarget(g)

        g.ResetTransform()

        DrawBloodBath(g)

        DrawPlayerHealthBar(g)

        DrawInstructions(g)

    End Sub


    Private Sub DrawHeroCollisionRing(g As Graphics)

        g.DrawEllipse(
            HeroCollisionRingPen,
            heroPos.X - HeroRadius,
            heroPos.Y - HeroRadius,
            HeroRadius * 2,
            HeroRadius * 2)

    End Sub

    Private Sub DrawBloodBath(g As Graphics)

        If heroHealth > 0 Then Return

        Using bloodBathBrush As New SolidBrush(Color.FromArgb(16, Color.Red))
            g.FillRectangle(bloodBathBrush, g.ClipBounds)
        End Using
    End Sub


    Private Sub ResolveMapObjectCollisions()

        For Each mapObject In mapObjects
            If mapObject.ObjectType = MapObjectType.Floor OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then

                Continue For

            End If


            If mapObject.ObjectType = MapObjectType.Column Then
                ResolveColumnCollision(mapObject.Bounds)
                Continue For
            End If

            Dim expanded As New RectangleF(
                mapObject.Bounds.X - HeroRadius,
                mapObject.Bounds.Y - HeroRadius,
                mapObject.Bounds.Width + HeroRadius * 2,
                mapObject.Bounds.Height + HeroRadius * 2)

            If Not expanded.Contains(heroPos) Then Continue For

            Dim pushLeft As Single = heroPos.X - expanded.Left
            Dim pushRight As Single = expanded.Right - heroPos.X
            Dim pushTop As Single = heroPos.Y - expanded.Top
            Dim pushBottom As Single = expanded.Bottom - heroPos.Y
            Dim smallestPush As Single = Math.Min(Math.Min(pushLeft, pushRight), Math.Min(pushTop, pushBottom))

            If smallestPush = pushLeft Then
                heroPos.X = expanded.Left
            ElseIf smallestPush = pushRight Then
                heroPos.X = expanded.Right
            ElseIf smallestPush = pushTop Then
                heroPos.Y = expanded.Top
            Else
                heroPos.Y = expanded.Bottom
            End If
        Next

    End Sub

    Private Sub ResolveColumnCollision(bounds As RectangleF)

        Dim centerX As Single = bounds.X + bounds.Width / 2.0F
        Dim centerY As Single = bounds.Y + bounds.Height / 2.0F
        Dim radiusX As Single = Math.Max(1.0F, bounds.Width / 2.0F + HeroRadius)
        Dim radiusY As Single = Math.Max(1.0F, bounds.Height / 2.0F + HeroRadius)
        Dim normalizedX As Single = (heroPos.X - centerX) / radiusX
        Dim normalizedY As Single = (heroPos.Y - centerY) / radiusY
        Dim distanceSquared As Single = normalizedX * normalizedX + normalizedY * normalizedY

        If distanceSquared > 1.0F Then Return

        If distanceSquared < 0.0001F Then
            heroPos.Y = centerY - radiusY
            Return
        End If

        Dim scale As Single = CSng(1.0 / Math.Sqrt(distanceSquared))
        heroPos.X = centerX + normalizedX * radiusX * scale
        heroPos.Y = centerY + normalizedY * radiusY * scale

    End Sub

    Private Sub DrawBackground(
        g As Graphics)

        g.Clear(Color.Black)


    End Sub


    Private Sub DrawEditorGrid(g As Graphics, view As PointF)

        Using gridPen As New Pen(Color.FromArgb(70, Color.White), 1.0F),
          majorGridPen As New Pen(Color.FromArgb(120, Color.LightBlue), 4.0F)

            Dim startX As Single = SnapToGrid(view.X) - GridSize
            Dim endX As Single = view.X + ClientSize.Width / editorZoom + GridSize
            Dim startY As Single = SnapToGrid(view.Y) - GridSize
            Dim endY As Single = view.Y + ClientSize.Height / editorZoom + GridSize

            Dim gridIndexX As Integer = CInt(Math.Floor(startX / GridSize))

            For x As Single = startX To endX Step GridSize
                Dim isMajor As Boolean = (gridIndexX Mod 15 = 0)
                g.DrawLine(If(isMajor, majorGridPen, gridPen), x, startY, x, endY)
                gridIndexX += 1
            Next

            Dim gridIndexY As Integer = CInt(Math.Floor(startY / GridSize))

            For y As Single = startY To endY Step GridSize
                Dim isMajor As Boolean = (gridIndexY Mod 15 = 0)
                g.DrawLine(If(isMajor, majorGridPen, gridPen), startX, y, endX, y)
                gridIndexY += 1
            Next

        End Using

    End Sub


    Private Sub DrawMapObjects(g As Graphics)

        For Each mapObject In mapObjects

            If mapObject.ObjectType = MapObjectType.Floor Then
                DrawMapObject(g, mapObject)
            End If

        Next

        DrawMapLights(g)

        For Each mapObject In mapObjects

            Select Case mapObject.ObjectType

                Case MapObjectType.Wall,
                 MapObjectType.Door,
                 MapObjectType.Column,
                 MapObjectType.HealthPotion,
                 MapObjectType.Light

                    DrawMapObject(g, mapObject)

            End Select

        Next

    End Sub


    Private Sub DrawMapObject(
    g As Graphics,
    mapObject As MapObject)

        If mapObject.ObjectType = MapObjectType.HealthPotion Then

            Using potionBrush As New SolidBrush(Color.LimeGreen)

                g.FillEllipse(
                potionBrush,
                mapObject.Bounds)

            End Using

            Using corkBrush As New SolidBrush(Color.SaddleBrown)

                g.FillEllipse(
                corkBrush,
                mapObject.Bounds.X + mapObject.Bounds.Width * 0.35F,
                mapObject.Bounds.Y + mapObject.Bounds.Width * 0.35F,
                mapObject.Bounds.Width * 0.35F,
                mapObject.Bounds.Height * 0.35F)

            End Using

            Using potionPen As New Pen(Color.White, 2)

                g.DrawEllipse(
                potionPen,
                mapObject.Bounds)

            End Using

        Else

            Dim fillColor As Color

            Select Case mapObject.ObjectType

                Case MapObjectType.Floor
                    fillColor = Color.FromArgb(75, 75, 75)

                Case MapObjectType.Wall
                    fillColor = Color.FromArgb(64, 64, 64)

                Case MapObjectType.Column
                    fillColor = Color.FromArgb(55, 55, 55)

                Case MapObjectType.Light
                    fillColor = Color.Gold

                Case Else

                    If mapEditorActive Then
                        fillColor = Color.Goldenrod
                    Else
                        fillColor = Color.Transparent
                    End If

            End Select

            If mapObject.ObjectType = MapObjectType.Column Then

                Using brush As New SolidBrush(fillColor)
                    g.FillEllipse(brush, mapObject.Bounds)
                End Using

            ElseIf mapObject.ObjectType = MapObjectType.Light Then

                If mapEditorActive Then

                    Using brush As New SolidBrush(Color.Gold)

                        g.FillEllipse(
                        brush,
                        mapObject.Bounds)

                    End Using

                    Using p As New Pen(Color.Yellow, 2)

                        g.DrawEllipse(
                        p,
                        mapObject.Bounds)

                    End Using

                End If

            Else

                Using brush As New SolidBrush(fillColor)

                    g.FillRectangle(
                    brush,
                    mapObject.Bounds)

                End Using

            End If

        End If

        If mapObject Is selectedMapObject Then

            Using selectionPen As New Pen(Color.Lime, 3)

                If mapObject.ObjectType = MapObjectType.Column OrElse
               mapObject.ObjectType = MapObjectType.Hero OrElse
               mapObject.ObjectType = MapObjectType.Boss OrElse
               mapObject.ObjectType = MapObjectType.Undead OrElse
               mapObject.ObjectType = MapObjectType.Light OrElse
               mapObject.ObjectType = MapObjectType.HealthPotion Then

                    g.DrawEllipse(
                    selectionPen,
                    mapObject.Bounds)

                Else

                    g.DrawRectangle(
                    selectionPen,
                    mapObject.Bounds.X,
                    mapObject.Bounds.Y,
                    mapObject.Bounds.Width,
                    mapObject.Bounds.Height)

                End If

            End Using

        End If

    End Sub


    Private Sub DrawMapLights(g As Graphics)

        For Each mapObject In mapObjects

            If mapObject.ObjectType <> MapObjectType.Light Then
                Continue For
            End If

            Dim center As New PointF(
            mapObject.Bounds.X + mapObject.Bounds.Width / 2.0F,
            mapObject.Bounds.Y + mapObject.Bounds.Height / 2.0F)

            Dim radius As Single = 180.0F

            Dim lightBounds As New RectangleF(
            center.X - radius,
            center.Y - radius,
            radius * 2,
            radius * 2)

            Using path As New GraphicsPath()

                path.AddEllipse(lightBounds)

                Using brush As New PathGradientBrush(path)

                    brush.CenterColor =
                    Color.FromArgb(
                        128,
                        Color.White)

                    brush.SurroundColors =
                    {
                        Color.FromArgb(
                            0,
                            Color.White)
                    }

                    g.FillPath(
                    brush,
                    path)

                End Using

                If mapEditorActive Then

                    ' Draw a border around the light for visibility in editor mode
                    g.DrawEllipse(Pens.Black, mapObject.Bounds)

                End If

            End Using

        Next



        'GridSize
    End Sub



    Private Sub DrawDarkness(g As Graphics)

        ' Draw darkness over the whole screen first.
        Using darknessBrush As New SolidBrush(Color.FromArgb(220, Color.Black))
            g.FillRectangle(darknessBrush, ClientRectangle)
        End Using

    End Sub


    Private Sub DrawHeroLight(g As Graphics)

        Dim lightBounds As New RectangleF(
        heroPos.X - HeroLightRadius - HeroLightRadius \ 15,
        heroPos.Y - HeroLightRadius,
        HeroLightRadius * 2,
        HeroLightRadius * 2)


        Using path As New GraphicsPath()

            path.AddEllipse(lightBounds)

            Using lightBrush As New PathGradientBrush(path)

                Dim blend As New ColorBlend()

                blend.Positions = New Single() {
                    0.0F,   ' center
                    0.8F,   ' middle
                    1.0F    ' edge
                }

                blend.Colors = New Color() {
                    Color.FromArgb(255, Color.Black),      ' fully visible
                    Color.FromArgb(180, Color.Black),    ' partially dark
                    Color.FromArgb(0, Color.Black)     ' full darkness
                }
                'blend.Colors = New Color() {
                '    Color.FromArgb(200, Color.Black),      ' fully visible
                '    Color.FromArgb(128, Color.Black),    ' partially dark
                '    Color.FromArgb(0, Color.Black)     ' full darkness
                '}

                lightBrush.InterpolationColors = blend

                g.FillPath(lightBrush, path)

            End Using

        End Using

    End Sub


    Private Sub DrawEditorOverlay(g As Graphics)


        ' Draw editor header
        g.DrawString(
            "EDITOR MODE",
            editorHeaderFont,
            Brushes.Gold,
            10,
            10)


        ' Draw instructions
        g.DrawString(
            "Click: Create   Click and Drag: Resize   Arrows: Pan   +/-: Zoom    0: Reset Zoom   Right-Click/Delete: Remove   Ctrl+S: Save   Ctrl+O: Open   E: Gameplay",
            editorInstructionFont,
            Brushes.WhiteSmoke,
            8,
            42)




        Dim buttonCount As Integer =
            [Enum].GetValues(GetType(MapObjectType)).Length

        'Dim toolbarWidth As Integer =
        '    buttonCount * 104 + 16


        Dim toolbarWidth As Integer =
            (buttonCount + 1) * 135 + 16



        ' Draw toolbar background
        Using toolbarBrush As New SolidBrush(
        Color.FromArgb(220, 20, 20, 20))

            'g.FillRectangle(
            '    toolbarBrush,
            '    10,
            '    73,
            '    848,
            '    48)

            g.FillRectangle(
                toolbarBrush,
                10,
                73,
                toolbarWidth,
                48)

        End Using

        Dim selectionButton As Rectangle = GetToolbarButtonBounds(0)
        Dim selectionColor As Color = If(selectionToolActive, Color.DarkGreen, Color.DimGray)
        Using selectionBrush As New SolidBrush(selectionColor)
            g.FillRectangle(selectionBrush, selectionButton)
        End Using
        g.DrawRectangle(Pens.White, selectionButton)
        Using selectionFormat As New StringFormat With {
            .Alignment = StringAlignment.Center,
            .LineAlignment = StringAlignment.Center}
            g.DrawString("Select", editorButtonFont, Brushes.White, selectionButton, selectionFormat)
        End Using

        For i As Integer = 0 To [Enum].GetValues(GetType(MapObjectType)).Length - 1

            'Dim button As New Rectangle(
            '    18 + i * 104,
            '    80,
            '    96,
            '    32)


            Dim button As New Rectangle(
                18 + (i + 1) * 135,
                80,
                125,
                32)



            Dim buttonColor As Color =
                 If(Not selectionToolActive AndAlso selectedMapType = CType(i, MapObjectType),
                   Color.DarkGreen,
                   Color.DimGray)

            Using brush As New SolidBrush(buttonColor)
                g.FillRectangle(brush, button)
            End Using

            g.DrawRectangle(Pens.White, button)

            Dim label As String =
                [Enum].GetName(
                    GetType(MapObjectType),
                    CType(i, MapObjectType))

            Dim sf As New StringFormat With {
                .Alignment = StringAlignment.Center,
                .LineAlignment = StringAlignment.Center
            }

            g.DrawString(
                label,
                editorButtonFont,
                Brushes.White,
                button,
                sf)

        Next

    End Sub


    Private Sub DrawHero(
        g As Graphics)

        Dim size As Integer = 40

        If heroAttackAnim > 0 Then

            size = 55

        End If

        Dim rect As New RectangleF(
            heroPos.X - size / 2,
            heroPos.Y - size / 2,
            size,
            size)

        Dim heroColor As Color
        If heroHealth <= 0 Then
            heroColor = Color.Gray
        ElseIf heroFlashTimer > 0 Then
            heroColor = Color.White
        Else
            heroColor = Color.DeepSkyBlue
        End If

        Using brush As New SolidBrush(heroColor)

            g.FillEllipse(
                brush,
                rect)

        End Using

        If selectedMapObject IsNot Nothing AndAlso
           selectedMapObject.ObjectType = MapObjectType.Hero Then
            Using selectionPen As New Pen(Color.Lime, 3)
                g.DrawEllipse(selectionPen,
                              heroPos.X - HeroRadius - 4,
                              heroPos.Y - HeroRadius - 4,
                              HeroRadius * 2 + 8,
                              HeroRadius * 2 + 8)
            End Using
        End If

        'g.DrawEllipse(
        '    Pens.White,
        '    rect.X,
        '    rect.Y,
        '    rect.Width,
        '    rect.Height)

    End Sub


    Private Sub DrawBoss(
        g As Graphics)

        If Not BossPlaced Then Return

        Dim brushColor As Color


        If bossHealth <= 0 Then

            brushColor = Color.Gray

        Else

            If bossFlashTimer > 0 Then

                brushColor = Color.White

            Else

                brushColor = Color.DarkRed

            End If


        End If


        Using brush As New SolidBrush(
            brushColor)

            g.FillEllipse(
                brush,
                BossBounds)

        End Using



        If pointerOnBoss Then

            Dim outerAlpha As Integer =
                CInt(20 + glowPulse * 40)

            Dim innerAlpha As Integer =
                CInt(60 + glowPulse * 80)

            Using glowPen1 As New Pen(
                    Color.FromArgb(outerAlpha, Color.OrangeRed), 12),
                  glowPen2 As New Pen(
                    Color.FromArgb(innerAlpha, Color.OrangeRed), 6),
                  ringPen As New Pen(
                    Color.OrangeRed, 3)

                g.DrawEllipse(
                    glowPen1,
                    BossBounds.X - 6,
                    BossBounds.Y - 6,
                    BossBounds.Width + 12,
                    BossBounds.Height + 12)

                g.DrawEllipse(
                    glowPen2,
                    BossBounds.X - 3,
                    BossBounds.Y - 3,
                    BossBounds.Width + 6,
                    BossBounds.Height + 6)

                g.DrawEllipse(ringPen, BossBounds)

            End Using

        Else

            Using ringPen As New Pen(Color.Black, 2)
                g.DrawEllipse(ringPen, BossBounds)
            End Using

        End If

        If selectedMapObject IsNot Nothing AndAlso
           selectedMapObject.ObjectType = MapObjectType.Boss Then
            Using selectionPen As New Pen(Color.Lime, 3)
                g.DrawEllipse(selectionPen,
                              BossBounds.X - 4,
                              BossBounds.Y - 4,
                              BossBounds.Width + 8,
                              BossBounds.Height + 8)
            End Using
        End If


        Using f As New Font(
            "Segoe UI",
            12,
            FontStyle.Bold)

            Dim text = "THE BIG RED ONE"

            Dim sz =
                g.MeasureString(text, f)

            g.DrawString(
                text,
                f,
                Brushes.OrangeRed,
                bossPos.X - sz.Width / 2,
                bossPos.Y + 75)

        End Using

    End Sub

    Private Sub DrawBossHealthBar(
        g As Graphics)

        If Not BossPlaced OrElse bossHealthBarTimer <= 0 Then Return

        Const width As Integer = 160
        Const height As Integer = 14

        Dim x As Single = bossPos.X - width / 2.0F
        Dim y As Single = bossPos.Y - BossRadius - height - 8

        g.FillRectangle(
            Brushes.Black,
            x - 2.0F,
            y - 2.0F,
            width + 4,
            height + 4)

        Dim pct As Single =
            CSng(bossHealth) /
            bossMaxHealth

        g.FillRectangle(
            Brushes.DarkRed,
            x,
            y,
            width,
            height)

        g.FillRectangle(
            Brushes.Red,
            x,
            y,
            width * pct,
            height)

        g.DrawRectangle(
            Pens.White,
            x,
            y,
            width,
            height)

        Dim hpText =
            $"{bossHealth}/{bossMaxHealth}"

        Using f As New Font(
            "Segoe UI",
            9,
            FontStyle.Bold)

            Dim sz =
                g.MeasureString(
                    hpText,
                    f)

            g.DrawString(
                hpText,
                f,
                Brushes.White,
                x + width / 2.0F - sz.Width / 2.0F,
                y - 2.0F)

        End Using

    End Sub

    Private Sub DrawDamageNumbers(
        g As Graphics)

        Using f As New Font(
            "Segoe UI",
            14,
            FontStyle.Bold)

            For Each dmg In damageTexts

                g.DrawString(
                    dmg.Value.ToString(),
                    f,
                    Brushes.Gold,
                    dmg.X,
                    dmg.Y)

            Next

        End Using

    End Sub



    Private Sub DrawInstructions(
        g As Graphics)

        Using f As New Font(
            "Segoe UI",
            15)

            g.DrawString(
                "Click To - Move to or Attack   CTRL+H - Hide/Show boss ranges   E - Editor",
                f,
                Brushes.White,
                20,
                ClientSize.Height - 40)

        End Using

        If bossHealth <= 0 Then

            Using f As New Font(
                "Segoe UI",
                24,
                FontStyle.Bold)

                Dim txt As String =
                    "BOSS DEFEATED"

                Dim sz =
                    g.MeasureString(txt, f)

                g.DrawString(
                    txt,
                    f,
                    Brushes.Gold,
                    CSng(ClientSize.Width / 2 - sz.Width / 2),
                    CSng(ClientSize.Height / 2))

            End Using

        End If



        If heroHealth <= 0 Then


            Using f As New Font("Segoe UI", 24, FontStyle.Bold)

                Using sf As New StringFormat()
                    sf.Alignment = StringAlignment.Center
                    sf.LineAlignment = StringAlignment.Center

                    g.DrawString(
                        "YOU DIED",
                        f,
                        Brushes.OrangeRed,
                        New RectangleF(0, 0, ClientSize.Width, ClientSize.Height),
                        sf)
                End Using

            End Using

        End If

        If heroHealth <= 0 OrElse bossHealth <= 0 Then
            Using buttonBrush As New SolidBrush(Color.FromArgb(220, 45, 45, 45))
                g.FillRectangle(buttonBrush, ResetButtonBounds)
            End Using

            g.DrawRectangle(Pens.White, ResetButtonBounds)

            Using buttonFont As New Font("Segoe UI", 12, FontStyle.Bold)
                Using sf As New StringFormat()
                    sf.Alignment = StringAlignment.Center
                    sf.LineAlignment = StringAlignment.Center
                    g.DrawString("RESET", buttonFont, Brushes.White,
                                 ResetButtonBounds, sf)
                End Using
            End Using
        End If

    End Sub


    Private Sub DrawFireballs(
    g As Graphics)

        For Each fireball In fireballs

            Dim r As Single = fireball.Radius

            Using brush As New SolidBrush(
                Color.Orange)

                g.FillEllipse(
                    brush,
                    fireball.Position.X - r,
                    fireball.Position.Y - r,
                    r * 2,
                    r * 2)

            End Using

            'g.DrawEllipse(
            '    Pens.Yellow,
            '    fireball.Position.X - r,
            '    fireball.Position.Y - r,
            '    r * 2,
            '    r * 2)

        Next

    End Sub

    Private Sub DrawPlayerHealthBar(
    g As Graphics)

        Const width As Integer = 512
        Const height As Integer = 32

        Dim x As Integer = 20
        Dim y As Integer = 20

        Dim pct As Single =
            CSng(heroHealth) /
            heroMaxHealth

        Dim lightGreyPen As New Pen(Color.FromArgb(200, 200, 200), 2)
        Dim grayOutlinePen As New Pen(Color.FromArgb(128, 128, 128), 2)
        Dim grayBrush As New SolidBrush(Color.FromArgb(32, 32, 32))
        Dim radius As Integer = 10

        ' Is the hero alive?
        If heroHealth > 0 Then
            ' Yes, the hero is alive. Draw the health bar in red.

            ' Draw the background of the health bar
            FillRoundedRectangle(
                g,
                New Rectangle(x, y, width, height),
                radius,
                Brushes.DarkRed)

            ' Draw the health bar
            FillRoundedRectangle(
                g,
                New Rectangle(x, y, width * pct, height),
                radius,
                Brushes.Red)

            ' Draw the outline of the health bar
            DrawRoundedRectangle(
                g,
                New Rectangle(x, y, width, height),
                radius,
                lightGreyPen)

        Else
            ' No, the hero is not alive. Draw a gray health bar

            ' Draw the background of the health bar
            FillRoundedRectangle(
                g,
                New Rectangle(x, y, width, height),
                radius,
                grayBrush)


            ' Draw the outline of the health bar
            DrawRoundedRectangle(
                g,
                New Rectangle(x, y, width, height),
                radius,
                grayOutlinePen)

        End If


        Using f As New Font("Segoe UI", 12, FontStyle.Bold)

            g.DrawString(
                $"Potions: {heroPotionCount} (Q)",
                f,
                Brushes.White,
                20,
                60)

        End Using


    End Sub

    Private Sub DrawRoundedRectangle(g As Graphics, rect As Rectangle, radius As Integer, pen As Pen)
        Using path As New GraphicsPath()
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90)
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90)
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90)
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90)
            path.CloseFigure()
            g.DrawPath(pen, path)
        End Using
    End Sub

    Private Sub FillRoundedRectangle(g As Graphics, rect As Rectangle, radius As Integer, brush As Brush)
        Using path As New GraphicsPath()
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90)
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90)
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90)
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90)
            path.CloseFigure()
            g.FillPath(brush, path)
        End Using
    End Sub


    Private Sub DrawMoveTarget(
    g As Graphics)

        If pendingAttack Then Return

        g.DrawEllipse(
        MoveTargetPen,
        heroTarget.X - 8,
        heroTarget.Y - 8,
        16,
        16)

    End Sub


    Private Sub DrawCombatIndicator(
    g As Graphics)

        If Not pendingAttack Then Return

        Using pen As New Pen(
            Color.Yellow,
            2)

            If pendingUndead IsNot Nothing Then
                g.DrawLine(pen, heroPos, pendingUndead.Position)
            ElseIf BossPlaced Then
                g.DrawLine(pen, heroPos, bossPos)
            End If

        End Using

    End Sub


    Private Sub DrawBossRadius(
    g As Graphics)

        g.DrawEllipse(
                BossMeleeRangePen,
                bossPos.X - BossRadius,
                bossPos.Y - BossRadius,
                BossRadius * 2,
                BossRadius * 2)



    End Sub


    Private Sub DrawBossRange(
    g As Graphics)



        If Not BossPlaced OrElse Not showBossRanges Then Return
        If selectedMapObject Is Nothing OrElse
           selectedMapObject.ObjectType <> MapObjectType.Boss Then Return


        ' Sight Range
        g.FillEllipse(
                BossSightRangeBrush,
                bossPos.X - bossSightRange,
                bossPos.Y - bossSightRange,
                bossSightRange * 2,
                bossSightRange * 2)

        g.DrawEllipse(
                BossSightRangePen,
                bossPos.X - bossSightRange,
                bossPos.Y - bossSightRange,
                bossSightRange * 2,
                bossSightRange * 2)


        If mapEditorActive Then

            DrawBossRangeHandle(
                g,
                bossSightRange,
                270.0F,
                BossSightRangePen.Color)

            DrawCenteredBossRangeLabel(g, "Sight Range", bossSightRange)


        End If

        ' Fireball Range
        Dim BossFireballRangeBrush = New SolidBrush(Color.FromArgb(16, Color.DarkOrange))

        g.FillEllipse(
        BossFireballRangeBrush,
        bossPos.X - bossFireballRange,
        bossPos.Y - bossFireballRange,
        bossFireballRange * 2,
        bossFireballRange * 2)

        g.DrawEllipse(
        BossRangePen,
        bossPos.X - bossFireballRange,
        bossPos.Y - bossFireballRange,
        bossFireballRange * 2,
        bossFireballRange * 2)



        If mapEditorActive Then
            DrawBossRangeHandle(
                g,
                bossFireballRange,
                0.0F,
                BossRangePen.Color)

            DrawCenteredBossRangeLabel(g, "Fireball Range", bossFireballRange)

        End If


        ' Preferred Distance
        Using bossPreferredDistanceBrush As New SolidBrush(Color.FromArgb(16, Color.Yellow))
            g.FillEllipse(
                bossPreferredDistanceBrush,
                bossPos.X - bossPreferredDistance,
                bossPos.Y - bossPreferredDistance,
                bossPreferredDistance * 2,
                bossPreferredDistance * 2)
        End Using

        g.DrawEllipse(
        BossPreferredDistancePen,
        bossPos.X - bossPreferredDistance,
        bossPos.Y - bossPreferredDistance,
        bossPreferredDistance * 2,
        bossPreferredDistance * 2)


        If mapEditorActive Then
            DrawBossRangeHandle(
                g,
                bossPreferredDistance,
                180.0F,
                BossPreferredDistancePen.Color)

            DrawCenteredBossRangeLabel(g, "Preferred Distance", bossPreferredDistance)


        End If



        ' Melee Range
        Dim displayedMeleeRange As Single =
        HeroRadius + BossRadius + bossMeleeReach

        Using bossMeleeRangeBrush As New SolidBrush(
            Color.FromArgb(16, Color.Red))

            g.FillEllipse(
                bossMeleeRangeBrush,
                bossPos.X - BossMeleeDisplayRange,
                bossPos.Y - BossMeleeDisplayRange,
                BossMeleeDisplayRange * 2,
                BossMeleeDisplayRange * 2)

        End Using

        g.DrawEllipse(
            BossMeleeRangePen,
            bossPos.X - BossMeleeDisplayRange,
            bossPos.Y - BossMeleeDisplayRange,
            BossMeleeDisplayRange * 2,
            BossMeleeDisplayRange * 2)

        If mapEditorActive Then


            DrawBossRangeHandle(
                g,
                BossMeleeDisplayRange,
                90.0F,
                BossMeleeRangePen.Color)

            DrawCenteredBossRangeLabel(
                g,
                $"Melee Reach ({CInt(bossMeleeReach)})",
                BossMeleeDisplayRange)


        End If



    End Sub


    Private Sub DrawBossRangeHandle(
    g As Graphics,
    radius As Single,
    angleDegrees As Single,
    color As Color)

        Const handleSize As Single = 14.0F

        Dim position As PointF =
        GetHandlePosition(
            radius,
            angleDegrees)

        Dim handleBounds As New RectangleF(
        position.X - handleSize / 2.0F,
        position.Y - handleSize / 2.0F,
        handleSize,
        handleSize)

        Using brush As New SolidBrush(color)
            g.FillEllipse(brush, handleBounds)
        End Using

        g.DrawEllipse(Pens.White, handleBounds)

    End Sub



    Private Sub DrawCenteredBossRangeLabel(
        g As Graphics,
        label As String,
        radius As Single)

        Using font As New Font("Segoe UI", 10)
            Dim textSize As SizeF = g.MeasureString(label, font)
            g.DrawString(
                label,
                font,
                Brushes.White,
                bossPos.X - textSize.Width / 2.0F,
                bossPos.Y - radius - textSize.Height - 4.0F)
        End Using

    End Sub

    Private Sub Form1_Resize(sender As Object, e As EventArgs) Handles Me.Resize

        HeroLightRadius = ClientSize.Width



    End Sub



    ' ============================================================
    '  SYSTEM THEME CHANGE DETECTION
    '
    '  Windows sends WM_SETTINGCHANGE whenever a system setting
    '  changes. We use this notification to detect Light/Dark
    '  theme changes and update the title bar appearance without
    '  requiring the application to restart.
    ' ============================================================
    Protected Overrides Sub WndProc(ByRef m As Message)

        Const WM_SETTINGCHANGE As Integer = &H1A

        If m.Msg = WM_SETTINGCHANGE Then
            windowManager?.ApplySystemTheme()
        End If

        MyBase.WndProc(m)


    End Sub


    Private Sub Form1_KeyUp(sender As Object, e As KeyEventArgs) Handles Me.KeyUp
        If e.KeyCode = Keys.F OrElse e.KeyCode = Keys.F11 Then
            fullscreenKeyDown = False
        End If


    End Sub

    Private Sub Form1_Shown(sender As Object, e As EventArgs) Handles Me.Shown

        Me.WindowState = FormWindowState.Maximized

    End Sub

End Class


Public Enum MapObjectType
    Floor
    Wall
    Door
    Column
    Hero
    Boss
    Undead
    Light
    HealthPotion
End Enum

Public Class NpcDefinition
    Public Property MapType As MapObjectType
    Public Property DisplayName As String
    Public Property MaxHealth As Integer
    Public Property Radius As Single
    Public Property MoveSpeed As Single
    Public Property SightRange As Single
    Public Property PreferredDistance As Single
    Public Property MeleeReach As Single
    Public Property MeleeDamage As Integer
    Public Property MeleeCooldown As Double
    Public Property Color As Color
    Public Property FlashColor As Color
    Public Property HealthBarColor As Color
End Class








'Public Class NpcState
'    Public Property Definition As NpcDefinition
'    Public Property MapObject As MapObject
'    Public Property Position As PointF
'    Public Property Health As Integer
'    Public Property Active As Boolean
'    Public Property AttackTimer As Double
'    Public Property FlashTimer As Double
'    Public Property HealthBarTimer As Double
'End Class

'Public Class NpcState

'    Public Property Definition As NpcDefinition

'    Public Property MapObject As MapObject

'    Public Property Position As PointF

'    Public Property Health As Integer

'    Public Property Active As Boolean

'    Public Property AttackTimer As Double

'    Public Property FlashTimer As Double

'    Public Property HealthBarTimer As Double

'    Public Property SightRange As Single

'    Public Property MeleeReach As Single

'End Class


Public Class NpcState

    Public Property Definition As NpcDefinition

    Public Property MapObject As MapObject

    Public Property Position As PointF

    Public Property Health As Integer

    Public Property Active As Boolean

    Public Property AttackTimer As Double

    Public Property FlashTimer As Double

    Public Property HealthBarTimer As Double

    Public Property SightRange As Single

    Public Property MeleeReach As Single

End Class



































'Public Class MapObject

'    Public Property ObjectType As MapObjectType

'    Public Property Bounds As RectangleF

'    Public Property LightRadius As Single = 200.0F

'    Public Property LightColor As Color = Color.Gold

'End Class




'Public Class MapObject

'    Public Property ObjectType As MapObjectType

'    Public Property Bounds As RectangleF

'    Public Property LightRadius As Single = 200.0F

'    Public Property LightColor As Color = Color.Gold

'    Public Property SightRange As Single = 150.0F

'    Public Property MeleeReach As Single = 8.0F

'End Class

Public Class MapObject

    Public Property ObjectType As MapObjectType

    Public Property Bounds As RectangleF

    Public Property LightRadius As Single = 200.0F

    Public Property LightColor As Color = Color.Gold

    Public Property SightRange As Single = 150.0F

    Public Property MeleeReach As Single = 8.0F

End Class













Public Class DamageText

    Public Property X As Single

    Public Property Y As Single

    Public Property Value As Integer

    Public Property Lifetime As Double

End Class


Public Class Fireball

    Public Property Position As PointF

    Public Property Velocity As PointF

    Public Property Radius As Single = 10

End Class