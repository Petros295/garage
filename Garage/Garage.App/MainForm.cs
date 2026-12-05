using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Garage.Data;
using Garage.Logic;

namespace Garage.App
{
    public class MainForm : Form
    {
        private readonly Panel _contentHost;
        private readonly Label _lblStatus;
        private readonly Panel _statusBar;
        private readonly ListBox _navList;

        private class ClientComboItem
        {
            public Owner Owner { get; set; }
            public override string ToString()
            {
                return string.IsNullOrWhiteSpace(Owner.Phone)
                    ? Owner.FullName
                    : string.Format("{0} ({1})", Owner.FullName, Owner.Phone);
            }
        }

        private class BoxComboItem
        {
            public int Number { get; set; }
            public string BoxNumber { get; set; }
            public string Sector { get; set; }
            public Car OccupiedBy { get; set; }
            public bool IsFree { get { return OccupiedBy == null; } }
            public override string ToString()
            {
                if (OccupiedBy == null)
                    return string.Format("Бокс № {0} (сектор {1}) — свободен", BoxNumber, Sector);
                return string.Format("Бокс № {0} (сектор {1}) — занят ({2})", BoxNumber, Sector, OccupiedBy.PlateNumber);
            }
        }

        private class GuardComboItem
        {
            public Guard Guard { get; set; }
            public override string ToString()
            {
                return string.Format("{0} ({1})", Guard.FullName, Guard.BadgeNumber);
            }
        }

        private class ClientCarsBar
        {
            public Panel Root { get; private set; }
            private readonly ComboBox _cmbClient;
            private readonly Label _lblSummary;
            private readonly DataGridView _gridCars;
            private bool _suppressEvent;

            public ClientCarsBar(Action<string> onPlateDoubleClick)
            {
                Root = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 148,
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Padding = new Padding(10, 8, 10, 8)
                };

                var topRow = new Panel { Dock = DockStyle.Top, Height = 32 };
                var lblTitle = new Label
                {
                    Text = "Арендатор и его автомобили:",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(2, 6),
                    AutoSize = true
                };
                _cmbClient = new ComboBox
                {
                    Location = new Point(215, 3),
                    Width = 340,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9.5f)
                };
                _lblSummary = new Label
                {
                    Location = new Point(570, 6),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = Color.FromArgb(45, 55, 72)
                };
                topRow.Controls.AddRange(new Control[] { lblTitle, _cmbClient, _lblSummary });

                _gridCars = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    BackgroundColor = Color.White
                };

                _cmbClient.SelectedIndexChanged += (s, e) =>
                {
                    if (!_suppressEvent) RenderSelectedClientCars();
                };

                if (onPlateDoubleClick != null)
                {
                    _gridCars.CellClick += (s, e) =>
                    {
                        if (e.RowIndex >= 0 && _gridCars.Rows[e.RowIndex].Cells["Госномер"].Value != null)
                            onPlateDoubleClick(_gridCars.Rows[e.RowIndex].Cells["Госномер"].Value.ToString());
                    };
                }

                Root.Controls.Add(_gridCars);
                Root.Controls.Add(topRow);
                RefreshClients(null);
            }

            public void RefreshClients(int? selectOwnerId)
            {
                _suppressEvent = true;
                int? currentId = selectOwnerId;
                if (!currentId.HasValue && _cmbClient.SelectedItem is ClientComboItem)
                    currentId = ((ClientComboItem)_cmbClient.SelectedItem).Owner.OwnerId;

                _cmbClient.Items.Clear();
                int targetIdx = 0;
                for (int i = 0; i < GarageDbContext.Owners.Count; i++)
                {
                    var ow = GarageDbContext.Owners[i];
                    _cmbClient.Items.Add(new ClientComboItem { Owner = ow });
                    if (currentId.HasValue && ow.OwnerId == currentId.Value)
                        targetIdx = i;
                }
                if (_cmbClient.Items.Count > 0)
                    _cmbClient.SelectedIndex = targetIdx;
                _suppressEvent = false;
                RenderSelectedClientCars();
            }

            public void SelectOwner(int ownerId)
            {
                for (int i = 0; i < _cmbClient.Items.Count; i++)
                {
                    var item = _cmbClient.Items[i] as ClientComboItem;
                    if (item != null && item.Owner.OwnerId == ownerId)
                    {
                        if (_cmbClient.SelectedIndex != i)
                            _cmbClient.SelectedIndex = i;
                        else
                            RenderSelectedClientCars();
                        return;
                    }
                }
            }

            private void RenderSelectedClientCars()
            {
                var item = _cmbClient.SelectedItem as ClientComboItem;
                if (item == null)
                {
                    _lblSummary.Text = "Нет выбранного арендатора";
                    _gridCars.DataSource = null;
                    return;
                }
                var cars = GarageDbContext.Cars.Where(c => c.OwnerId == item.Owner.OwnerId).ToList();
                _lblSummary.Text = string.Format("Закреплено автомобилей: {0}", cars.Count);
                _gridCars.DataSource = cars.Select(c => new
                {
                    Госномер = c.PlateNumber,
                    Автомобиль = (c.BrandName + " " + c.ModelName).Trim(),
                    Цвет = c.ColorName,
                    Бокс = string.IsNullOrWhiteSpace(c.BoxNumber) ? "—" : string.Format("№ {0} (сектор {1})", c.BoxNumber, c.Sector),
                    Допуск = c.StatusName,
                    На_территории = GarageDbContext.JournalRecords.Any(r => r.CarId == c.CarId && r.Status == "открыта") ? "да" : "нет"
                }).ToList();
            }
        }

        public MainForm()
        {
            Text = "ПС «Автомобильный гараж» · ГСК на 150 боксов";
            Size = new Size(1180, 790);
            MinimumSize = new Size(1120, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(246, 248, 250);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(27, 34, 44) };
            var lblHeader = new Label
            {
                Text = "ПС «Автомобильный гараж» · ГСК на 150 боксов",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(14, 11),
                AutoSize = true
            };
            var lblUser = new Label
            {
                Text = string.Format("{0} · {1} · {2:dd.MM.yyyy}", AppSession.CurrentUser.FullName, AppSession.RoleName, DateTime.Today),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(620, 12),
                AutoSize = true
            };
            topBar.Controls.Add(lblHeader);
            topBar.Controls.Add(lblUser);

            _statusBar = new Panel { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.FromArgb(226, 244, 233) };
            _lblStatus = new Label
            {
                Text = "Готово. Вы вошли как: " + AppSession.CurrentUser.FullName,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(12, 5),
                AutoSize = true
            };
            _statusBar.Controls.Add(_lblStatus);

            var navPanel = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Color.White };
            _navList = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5f),
                BorderStyle = BorderStyle.None,
                ItemHeight = 32
            };

            if (AppSession.RoleName == "председательГСК")
                _navList.Items.AddRange(new object[] { "Шлагбаум", "Журнал", "Арендаторы и автомобили", "Сторожа и смены", "Отчёты", "Администрирование" });
            else
                _navList.Items.AddRange(new object[] { "Шлагбаум", "Журнал", "Сторожа и смены", "Отчёты" });

            _navList.SelectedIndexChanged += (s, e) => ShowSection(_navList.SelectedItem as string);
            navPanel.Controls.Add(_navList);

            _contentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

            Controls.Add(_contentHost);
            Controls.Add(navPanel);
            Controls.Add(_statusBar);
            Controls.Add(topBar);

            _navList.SelectedIndex = 0;
        }

        private void SetStatus(string text, bool isError = false)
        {
            _lblStatus.Text = text;
            _statusBar.BackColor = isError ? Color.FromArgb(251, 231, 229) : Color.FromArgb(226, 244, 233);
        }

        private void ShowSection(string section)
        {
            _contentHost.Controls.Clear();
            if (section == "Шлагбаум") BuildBarrierView();
            else if (section == "Журнал") BuildJournalView();
            else if (section == "Арендаторы и автомобили") BuildTenantsCarsView();
            else if (section == "Сторожа и смены") BuildShiftsView();
            else if (section == "Отчёты") BuildReportsView();
            else if (section == "Администрирование") BuildAdminView();
        }

        private void BuildBarrierView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            var title = new Label { Text = "Шлагбаум — регистрация проезда", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true };

            var leftCard = new Panel { Location = new Point(6, 38), Size = new Size(420, 465), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            leftCard.Controls.Add(new Label { Text = "Регистрация проезда через шлагбаум (Вх1)", Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(14, 12), AutoSize = true });
            var openSh = GarageDbContext.Shifts.FirstOrDefault(s => s.StatusName == "открыта");
            leftCard.Controls.Add(new Label
            {
                Text = openSh != null ? "Активная смена: № " + openSh.ShiftId + ", сторож " + openSh.Guard.FullName : "Внимание: смена не открыта!",
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(14, 38),
                AutoSize = true
            });

            leftCard.Controls.Add(new Label { Text = "Государственный регистрационный знак ТС:", Font = new Font("Segoe UI", 9.5f), Location = new Point(14, 68), AutoSize = true });
            var txtPlate = new TextBox { Text = "А814КВ193", Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(14, 90), Width = 385 };
            leftCard.Controls.Add(txtPlate);

            var btnIn = new Button { Text = "Въезд на территорию", Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(14, 132), Size = new Size(188, 36) };
            var btnOut = new Button { Text = "Выезд с территории", Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.FromArgb(203, 210, 217), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat, Location = new Point(211, 132), Size = new Size(188, 36) };
            leftCard.Controls.Add(btnIn);
            leftCard.Controls.Add(btnOut);

            var decisionBox = new Panel { Location = new Point(14, 184), Size = new Size(385, 225), BackColor = Color.FromArgb(236, 253, 245), BorderStyle = BorderStyle.FixedSingle };
            var lblDecTitle = new Label { Text = "ПРОЕЗД РАЗРЕШЁН (ВЪЕЗД)", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.FromArgb(6, 95, 70), Location = new Point(12, 12), AutoSize = true };
            var lblDecBody = new Label
            {
                Text = "Госномер ТС: А814КВ193\r\nАвтомобиль: LADA Vesta NG (белый)\r\nАрендатор: Петросян Павел Юрьевич\r\nГаражный бокс: № 41 (сектор А)\r\nСтатус допуска: допущен (правила 1–3 выполнены)",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(6, 78, 59),
                Location = new Point(12, 42),
                Size = new Size(360, 170)
            };
            decisionBox.Controls.Add(lblDecTitle);
            decisionBox.Controls.Add(lblDecBody);
            leftCard.Controls.Add(decisionBox);

            var rightCard = new Panel { Location = new Point(440, 38), Size = new Size(465, 465), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var lblRightTitle = new Label { Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(14, 12), AutoSize = true };
            var gridPresent = new DataGridView
            {
                Location = new Point(14, 42),
                Size = new Size(435, 405),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            rightCard.Controls.Add(lblRightTitle);
            rightCard.Controls.Add(gridPresent);

            var clientBar = new ClientCarsBar(plate =>
            {
                txtPlate.Text = plate;
                SetStatus("Подставлен госномер выбранного автомобиля: " + plate);
            });

            Action refreshRight = () =>
            {
                var openRecs = GarageDbContext.JournalRecords.Where(r => r.Status == "открыта").OrderByDescending(r => r.EntryTime).ToList();
                lblRightTitle.Text = "Автомобили на территории ГСК в текущий момент: N(t) = " + openRecs.Count;
                gridPresent.DataSource = openRecs.Select(r => new
                {
                    Госномер = r.Car.PlateNumber,
                    Автомобиль = r.Car.BrandName + " " + r.Car.ModelName,
                    Арендатор = r.Car.Owner.LastName,
                    Бокс = r.Car.BoxNumber,
                    Въезд = r.EntryTime.ToString("HH:mm"),
                    Стоянка_мин = Calculator.DurationMinutes(r.EntryTime, null)
                }).ToList();
            };

            gridPresent.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && gridPresent.Rows[e.RowIndex].Cells["Госномер"].Value != null)
                {
                    string plate = gridPresent.Rows[e.RowIndex].Cells["Госномер"].Value.ToString();
                    txtPlate.Text = plate;
                    var car = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == plate);
                    if (car != null) clientBar.SelectOwner(car.OwnerId);
                }
            };

            btnIn.Click += (s, e) =>
            {
                try
                {
                    var res = new CheckpointService().RegisterEntry(txtPlate.Text);
                    decisionBox.BackColor = res.Allowed ? Color.FromArgb(236, 253, 245) : Color.FromArgb(254, 242, 242);
                    lblDecTitle.ForeColor = res.Allowed ? Color.FromArgb(6, 95, 70) : Color.FromArgb(153, 27, 27);
                    lblDecBody.ForeColor = lblDecTitle.ForeColor;
                    lblDecTitle.Text = res.Title;
                    lblDecBody.Text = res.Details;
                    SetStatus(res.Title + " — " + txtPlate.Text, !res.Allowed);
                    refreshRight();
                    clientBar.RefreshClients(null);
                }
                catch (Exception ex) { SetStatus(ex.Message, true); }
            };

            btnOut.Click += (s, e) =>
            {
                try
                {
                    var res = new CheckpointService().RegisterExit(txtPlate.Text);
                    decisionBox.BackColor = res.Allowed ? Color.FromArgb(236, 253, 245) : Color.FromArgb(254, 242, 242);
                    lblDecTitle.ForeColor = res.Allowed ? Color.FromArgb(6, 95, 70) : Color.FromArgb(153, 27, 27);
                    lblDecBody.ForeColor = lblDecTitle.ForeColor;
                    lblDecTitle.Text = res.Title;
                    lblDecBody.Text = res.Details;
                    SetStatus(res.Title + " — " + txtPlate.Text, !res.Allowed);
                    refreshRight();
                    clientBar.RefreshClients(null);
                }
                catch (Exception ex) { SetStatus(ex.Message, true); }
            };

            refreshRight();
            mainArea.Controls.AddRange(new Control[] { title, leftCard, rightCard });
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }

        private void BuildJournalView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            mainArea.Controls.Add(new Label { Text = "Журнал прихода и ухода автомобилей через шлагбаум (Вых2)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true });

            var txtFilter = new TextBox { Location = new Point(6, 40), Width = 220, Font = new Font("Segoe UI", 10) };
            var btnFilter = new Button { Text = "Фильтровать", Location = new Point(236, 38), Size = new Size(110, 28), BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var btnExport = new Button { Text = "Экспорт в CSV / Excel", Location = new Point(356, 38), Size = new Size(160, 28) };

            var grid = new DataGridView
            {
                Location = new Point(6, 76),
                Size = new Size(895, 425),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            var clientBar = new ClientCarsBar(null);

            Action load = () =>
            {
                var q = (txtFilter.Text ?? "").Trim().ToUpperInvariant();
                var list = GarageDbContext.JournalRecords
                    .Where(r => string.IsNullOrEmpty(q) || r.Car.PlateNumber.Contains(q) || r.Car.Owner.LastName.ToUpperInvariant().Contains(q))
                    .OrderByDescending(r => r.RecordId)
                    .Select(r => new
                    {
                        Номер = r.RecordId,
                        Госномер = r.Car.PlateNumber,
                        Автомобиль = r.Car.BrandName + " " + r.Car.ModelName,
                        Арендатор = r.Car.Owner.FullName,
                        Бокс = r.Car.BoxNumber,
                        Въезд = r.EntryTime.ToString("dd.MM.yyyy HH:mm"),
                        Выезд = r.ExitTime.HasValue ? r.ExitTime.Value.ToString("dd.MM.yyyy HH:mm") : "на территории",
                        Стоянка_мин = Calculator.DurationMinutes(r.EntryTime, r.ExitTime),
                        Сторож = r.EntryShift != null && r.EntryShift.Guard != null ? r.EntryShift.Guard.FullName : "—",
                        Статус = r.Status
                    }).ToList();
                grid.DataSource = list;
            };

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].Cells["Госномер"].Value != null)
                {
                    string plate = grid.Rows[e.RowIndex].Cells["Госномер"].Value.ToString();
                    var car = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == plate);
                    if (car != null) clientBar.SelectOwner(car.OwnerId);
                }
            };

            btnFilter.Click += (s, e) => load();
            btnExport.Click += (s, e) =>
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Журнал_проездов_ГСК.csv");
                var sb = new StringBuilder();
                sb.AppendLine("№;Госномер;Автомобиль;Арендатор;Бокс;Въезд;Выезд;Стоянка (мин);Статус");
                foreach (var r in GarageDbContext.JournalRecords.OrderByDescending(x => x.RecordId))
                    sb.AppendLine(string.Format("{0};{1};{2} {3};{4};{5};{6:dd.MM.yyyy HH:mm};{7};{8};{9}",
                        r.RecordId, r.Car.PlateNumber, r.Car.BrandName, r.Car.ModelName, r.Car.Owner.FullName, r.Car.BoxNumber,
                        r.EntryTime, r.ExitTime.HasValue ? r.ExitTime.Value.ToString("dd.MM.yyyy HH:mm") : "на территории",
                        Calculator.DurationMinutes(r.EntryTime, r.ExitTime), r.Status));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                SetStatus("Журнал выгружен на Рабочий стол: " + path);
            };

            load();
            mainArea.Controls.AddRange(new Control[] { txtFilter, btnFilter, btnExport, grid });
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }

        private void BuildTenantsCarsView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            mainArea.Controls.Add(new Label { Text = "Ведение списков арендаторов и автомобилей (Задача 1)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true });

            var tabs = new TabControl { Location = new Point(6, 36), Size = new Size(560, 470), Font = new Font("Segoe UI", 10) };
            var tabCars = new TabPage("Список автомобилей");
            var tabOwners = new TabPage("Список арендаторов");

            var gridCars = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabCars.Controls.Add(gridCars);

            var gridOwners = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabOwners.Controls.Add(gridOwners);
            tabs.TabPages.Add(tabCars);
            tabs.TabPages.Add(tabOwners);

            // Правая панель: блок 1 — Привязать авто к арендатору + привязка бокса к машине; блок 2 — Новый арендатор
            var cardCar = new Panel { Location = new Point(576, 36), Size = new Size(326, 305), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardCar.Controls.Add(new Label { Text = "1. Привязать автомобиль к арендатору", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 8), AutoSize = true });

            cardCar.Controls.Add(new Label { Text = "Выберите арендатора:", Location = new Point(12, 32), AutoSize = true });
            var cmbOwner = new ComboBox { Location = new Point(12, 50), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };

            cardCar.Controls.Add(new Label { Text = "Госномер (А123ВС93):", Location = new Point(12, 80), AutoSize = true });
            var txtPlate = new TextBox { Text = "У814КВ193", Location = new Point(12, 98), Width = 160, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };

            cardCar.Controls.Add(new Label { Text = "Допуск:", Location = new Point(182, 80), AutoSize = true });
            var cmbStatus = new ComboBox { Location = new Point(182, 98), Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
            cmbStatus.Items.AddRange(new object[] { "допущен", "запрещён" });
            cmbStatus.SelectedIndex = 0;

            cardCar.Controls.Add(new Label { Text = "Марка и модель:", Location = new Point(12, 130), AutoSize = true });
            var txtBrand = new TextBox { Text = "LADA Vesta NG", Location = new Point(12, 148), Width = 190, Font = new Font("Segoe UI", 10) };

            cardCar.Controls.Add(new Label { Text = "Цвет:", Location = new Point(212, 130), AutoSize = true });
            var txtColor = new TextBox { Text = "белый", Location = new Point(212, 148), Width = 100, Font = new Font("Segoe UI", 10) };

            var lblBoxTitle = new Label { Text = "Выбор бокса (свободные / занятые):", Location = new Point(12, 176), AutoSize = true };
            var cmbCarBox = new ComboBox { Location = new Point(12, 194), Width = 232, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9f) };

            cardCar.Controls.Add(new Label { Text = "Сектор:", Location = new Point(252, 176), AutoSize = true });
            var txtCarSector = new TextBox { Text = "А", Location = new Point(252, 194), Width = 60, Font = new Font("Segoe UI", 9.5f) };

            var lblFreeBoxes = new Label { Text = "Свободно боксов: 143 из 150", Location = new Point(12, 221), AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(6, 95, 70) };

            var chkCustom = new CheckBox { Text = "Нестандартный госномер (ТЗ, п. 3.8)", Location = new Point(12, 242), AutoSize = true };
            var btnSaveCar = new Button { Text = "Проверить и сохранить авто", BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 266), Size = new Size(300, 32), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

            cardCar.Controls.AddRange(new Control[] { cmbOwner, txtPlate, cmbStatus, txtBrand, txtColor, lblBoxTitle, cmbCarBox, txtCarSector, lblFreeBoxes, chkCustom, btnSaveCar });

            // Карточка 2: Добавить нового арендатора (без привязки к боксу!)
            var cardOwner = new Panel { Location = new Point(576, 350), Size = new Size(326, 156), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardOwner.Controls.Add(new Label { Text = "2. Новый арендатор", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 8), AutoSize = true });

            cardOwner.Controls.Add(new Label { Text = "Фамилия, Имя, Отчество:", Location = new Point(12, 32), AutoSize = true });
            var txtFio = new TextBox { Text = "Кравцов Роман Олегович", Location = new Point(12, 50), Width = 185, Font = new Font("Segoe UI", 9.5f) };

            cardOwner.Controls.Add(new Label { Text = "Телефон:", Location = new Point(205, 32), AutoSize = true });
            var txtPhone = new TextBox { Text = "+79181122334", Location = new Point(205, 50), Width = 107, Font = new Font("Segoe UI", 9.5f) };

            var btnSaveOwner = new Button { Text = "Добавить арендатора в список", BackColor = Color.FromArgb(45, 55, 72), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 92), Size = new Size(300, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            cardOwner.Controls.AddRange(new Control[] { txtFio, txtPhone, btnSaveOwner });

            var clientBar = new ClientCarsBar(null);

            Action refreshData = () =>
            {
                int prevIdx = cmbOwner.SelectedIndex;
                cmbOwner.Items.Clear();
                foreach (var ow in GarageDbContext.Owners)
                    cmbOwner.Items.Add(new ClientComboItem { Owner = ow });
                if (cmbOwner.Items.Count > 0)
                    cmbOwner.SelectedIndex = (prevIdx >= 0 && prevIdx < cmbOwner.Items.Count) ? prevIdx : 0;

                gridCars.DataSource = GarageDbContext.Cars.Select(c => new
                {
                    Госномер = c.PlateNumber,
                    Марка_модель = c.BrandName + " " + c.ModelName,
                    Цвет = c.ColorName,
                    Бокс = string.IsNullOrWhiteSpace(c.BoxNumber) ? "—" : c.BoxNumber + " (" + c.Sector + ")",
                    Арендатор = c.Owner.FullName,
                    Статус = c.StatusName
                }).ToList();

                gridOwners.DataSource = GarageDbContext.Owners.Select(o => new
                {
                    ID = o.OwnerId,
                    ФИО_арендатора = o.FullName,
                    Телефон = o.Phone,
                    Машин = GarageDbContext.Cars.Count(c => c.OwnerId == o.OwnerId),
                    Активен = o.IsActive ? "да" : "нет"
                }).ToList();

                cmbCarBox.Items.Clear();
                int freeCount = 0;
                int firstFreeIdx = -1;
                for (int b = 1; b <= 150; b++)
                {
                    string bStr = b.ToString();
                    string bPad = b < 10 ? "0" + bStr : bStr;
                    string sec = b <= 50 ? "А" : (b <= 100 ? "Б" : "В");
                    var occ = GarageDbContext.Cars.FirstOrDefault(c =>
                    {
                        int parsed;
                        if (int.TryParse((c.BoxNumber ?? "").Trim(), out parsed))
                            return parsed == b;
                        return string.Equals((c.BoxNumber ?? "").Trim(), bStr, StringComparison.OrdinalIgnoreCase);
                    });
                    if (occ == null)
                    {
                        freeCount++;
                        if (firstFreeIdx < 0) firstFreeIdx = cmbCarBox.Items.Count;
                    }
                    cmbCarBox.Items.Add(new BoxComboItem { Number = b, BoxNumber = bPad, Sector = sec, OccupiedBy = occ });
                }
                if (firstFreeIdx >= 0) cmbCarBox.SelectedIndex = firstFreeIdx;
                else if (cmbCarBox.Items.Count > 0) cmbCarBox.SelectedIndex = 0;
                lblFreeBoxes.Text = string.Format("Свободно боксов: {0} из 150", freeCount);

                var selItem = cmbOwner.SelectedItem as ClientComboItem;
                clientBar.RefreshClients(selItem != null ? (int?)selItem.Owner.OwnerId : null);
            };

            cmbCarBox.SelectedIndexChanged += (s, e) =>
            {
                var bi = cmbCarBox.SelectedItem as BoxComboItem;
                if (bi != null) txtCarSector.Text = bi.Sector;
            };

            cmbOwner.SelectedIndexChanged += (s, e) =>
            {
                var selItem = cmbOwner.SelectedItem as ClientComboItem;
                if (selItem != null) clientBar.SelectOwner(selItem.Owner.OwnerId);
            };

            gridOwners.SelectionChanged += (s, e) =>
            {
                if (gridOwners.CurrentRow != null && gridOwners.CurrentRow.Index >= 0 && gridOwners.CurrentRow.Index < cmbOwner.Items.Count)
                    cmbOwner.SelectedIndex = gridOwners.CurrentRow.Index;
            };

            gridCars.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && gridCars.Rows[e.RowIndex].Cells["Госномер"].Value != null)
                {
                    string plate = gridCars.Rows[e.RowIndex].Cells["Госномер"].Value.ToString();
                    var car = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == plate);
                    if (car != null)
                    {
                        clientBar.SelectOwner(car.OwnerId);
                        for (int i = 0; i < cmbOwner.Items.Count; i++)
                        {
                            var ci = cmbOwner.Items[i] as ClientComboItem;
                            if (ci != null && ci.Owner.OwnerId == car.OwnerId)
                            {
                                cmbOwner.SelectedIndex = i;
                                break;
                            }
                        }
                    }
                }
            };

            btnSaveCar.Click += (s, e) =>
            {
                var selectedItem = cmbOwner.SelectedItem as ClientComboItem;
                if (selectedItem == null)
                {
                    SetStatus("Выберите арендатора из выпадающего списка.", true);
                    return;
                }
                var selectedOwner = selectedItem.Owner;
                var norm = Calculator.NormalizePlate(txtPlate.Text);
                if (!Calculator.IsValidPlate(norm, chkCustom.Checked))
                {
                    SetStatus("Ошибка: госномер «" + txtPlate.Text + "» не соответствует формату А123ВС93 (ТЗ, п. 3.8).", true);
                    return;
                }
                var boxItem = cmbCarBox.SelectedItem as BoxComboItem;
                if (boxItem == null)
                {
                    SetStatus("Выберите бокс из выпадающего списка.", true);
                    return;
                }
                if (!boxItem.IsFree)
                {
                    SetStatus("Бокс № " + boxItem.BoxNumber + " уже занят автомобилем " + boxItem.OccupiedBy.PlateNumber + ". Выберите свободный бокс.", true);
                    return;
                }
                var boxNum = boxItem.BoxNumber;
                var dup = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == norm);
                if (dup != null)
                {
                    SetStatus("Госномер " + norm + " уже закреплён за арендатором " + dup.Owner.FullName + " (бокс № " + dup.BoxNumber + ").", true);
                    return;
                }
                var parts = (txtBrand.Text ?? "LADA Vesta").Trim().Split(new[] { ' ' }, 2);
                var statusStr = cmbStatus.SelectedItem != null ? cmbStatus.SelectedItem.ToString() : "допущен";
                var sectorStr = string.IsNullOrWhiteSpace(txtCarSector.Text) ? "А" : txtCarSector.Text.Trim();
                var newCar = new Car
                {
                    CarId = GarageDbContext.Cars.Max(x => x.CarId) + 1,
                    PlateNumber = norm,
                    OwnerId = selectedOwner.OwnerId,
                    Owner = selectedOwner,
                    BoxNumber = boxNum,
                    Sector = sectorStr,
                    BrandName = parts[0],
                    ModelName = parts.Length > 1 ? parts[1] : "",
                    ColorName = (txtColor.Text ?? "белый").Trim(),
                    StatusName = statusStr,
                    IsCustomPlate = chkCustom.Checked,
                    RegisteredAt = DateTime.Today
                };
                GarageDbContext.Cars.Add(newCar);
                AppSession.AddAudit("cars", "Сохранён автомобиль " + norm + " (бокс № " + boxNum + ") за арендатором " + selectedOwner.LastName);
                refreshData();
                clientBar.SelectOwner(selectedOwner.OwnerId);
                SetStatus("Автомобиль " + norm + " (бокс № " + boxNum + ") успешно привязан к арендатору: " + selectedOwner.FullName + ".");
            };

            btnSaveOwner.Click += (s, e) =>
            {
                var fio = (txtFio.Text ?? "").Trim();
                if (string.IsNullOrEmpty(fio))
                {
                    SetStatus("Укажите ФИО арендатора.", true);
                    return;
                }
                var parts = fio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var newOwner = new Owner
                {
                    OwnerId = GarageDbContext.Owners.Max(o => o.OwnerId) + 1,
                    LastName = parts.Length > 0 ? parts[0] : fio,
                    FirstName = parts.Length > 1 ? parts[1] : "",
                    Patronymic = parts.Length > 2 ? parts[2] : "",
                    Phone = (txtPhone.Text ?? "").Trim(),
                    JoinedDate = DateTime.Today,
                    IsActive = true
                };
                GarageDbContext.Owners.Add(newOwner);
                AppSession.AddAudit("owners", "Добавлен арендатор " + newOwner.FullName);
                refreshData();
                cmbOwner.SelectedIndex = cmbOwner.Items.Count - 1;
                clientBar.SelectOwner(newOwner.OwnerId);
                SetStatus("Арендатор " + newOwner.FullName + " добавлен и выбран в списке!");
            };

            refreshData();
            mainArea.Controls.AddRange(new Control[] { tabs, cardCar, cardOwner });
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }

        private void BuildShiftsView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            mainArea.Controls.Add(new Label { Text = "Учёт дежурств сторожей шлагбаума и график смен (Задача 4)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true });

            var btnOpen = new Button { Text = "Открыть выбранную смену", Location = new Point(6, 38), Size = new Size(200, 30), BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var btnClose = new Button { Text = "Закрыть текущую смену", Location = new Point(216, 38), Size = new Size(200, 30) };

            var tabs = new TabControl { Location = new Point(6, 76), Size = new Size(560, 425), Font = new Font("Segoe UI", 10) };
            var tabShifts = new TabPage("График смен");
            var tabGuards = new TabPage("Список сторожей");

            var gridShifts = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabShifts.Controls.Add(gridShifts);

            var gridGuards = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabGuards.Controls.Add(gridGuards);
            tabs.TabPages.Add(tabShifts);
            tabs.TabPages.Add(tabGuards);

            // Правая панель: блок 1 — Добавить нового сторожа; блок 2 — Назначить смену сторожу
            var cardGuard = new Panel { Location = new Point(576, 38), Size = new Size(326, 232), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardGuard.Controls.Add(new Label { Text = "1. Добавить нового сторожа", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 8), AutoSize = true });

            cardGuard.Controls.Add(new Label { Text = "Фамилия, Имя, Отчество:", Location = new Point(12, 34), AutoSize = true });
            var txtGuardFio = new TextBox { Text = "Волков Андрей Петрович", Location = new Point(12, 52), Width = 300, Font = new Font("Segoe UI", 9.5f) };

            cardGuard.Controls.Add(new Label { Text = "Табельный номер:", Location = new Point(12, 84), AutoSize = true });
            var txtBadge = new TextBox { Text = "СТ-004", Location = new Point(12, 102), Width = 135, Font = new Font("Segoe UI", 9.5f) };

            cardGuard.Controls.Add(new Label { Text = "Телефон:", Location = new Point(157, 84), AutoSize = true });
            var txtGuardPhone = new TextBox { Text = "+79184445566", Location = new Point(157, 102), Width = 155, Font = new Font("Segoe UI", 9.5f) };

            var btnAddGuard = new Button { Text = "Добавить сторожа в список", BackColor = Color.FromArgb(45, 55, 72), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 144), Size = new Size(300, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            cardGuard.Controls.AddRange(new Control[] { txtGuardFio, txtBadge, txtGuardPhone, btnAddGuard });

            var cardShift = new Panel { Location = new Point(576, 280), Size = new Size(326, 221), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardShift.Controls.Add(new Label { Text = "2. Запланировать смену сторожу", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 8), AutoSize = true });

            cardShift.Controls.Add(new Label { Text = "Выберите сторожа:", Location = new Point(12, 34), AutoSize = true });
            var cmbGuard = new ComboBox { Location = new Point(12, 52), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };

            cardShift.Controls.Add(new Label { Text = "Дата смены:", Location = new Point(12, 84), AutoSize = true });
            var dtpShiftDate = new DateTimePicker { Location = new Point(12, 102), Width = 175, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 9.5f) };

            cardShift.Controls.Add(new Label { Text = "№ смены:", Location = new Point(197, 84), AutoSize = true });
            var cmbShiftNum = new ComboBox { Location = new Point(197, 102), Width = 115, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
            cmbShiftNum.Items.AddRange(new object[] { "1", "2" });
            cmbShiftNum.SelectedIndex = 0;

            var btnAddShift = new Button { Text = "Добавить смену в график", BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 144), Size = new Size(300, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            cardShift.Controls.AddRange(new Control[] { cmbGuard, dtpShiftDate, cmbShiftNum, btnAddShift });

            var clientBar = new ClientCarsBar(null);

            Action load = () =>
            {
                gridShifts.DataSource = GarageDbContext.Shifts.Select(s => new
                {
                    Номер_смены = s.ShiftId,
                    Дата = s.ShiftDate.ToString("dd.MM.yyyy"),
                    Смена = s.ShiftNum,
                    Дежурный_сторож = s.Guard.FullName,
                    Табельный_номер = s.Guard.BadgeNumber,
                    Начало = s.ActualStart.HasValue ? s.ActualStart.Value.ToString("dd.MM HH:mm") : "—",
                    Окончание = s.ActualEnd.HasValue ? s.ActualEnd.Value.ToString("dd.MM HH:mm") : "—",
                    Статус = s.StatusName
                }).ToList();

                gridGuards.DataSource = GarageDbContext.Guards.Select(g => new
                {
                    ID = g.GuardId,
                    Табельный_номер = g.BadgeNumber,
                    ФИО_сторожа = g.FullName,
                    Телефон = g.Phone,
                    Принят = g.HiredDate.ToString("dd.MM.yyyy"),
                    Работает = g.IsWorking ? "да" : "нет"
                }).ToList();

                int prevIdx = cmbGuard.SelectedIndex;
                cmbGuard.Items.Clear();
                foreach (var g in GarageDbContext.Guards)
                    cmbGuard.Items.Add(new GuardComboItem { Guard = g });
                if (cmbGuard.Items.Count > 0)
                    cmbGuard.SelectedIndex = (prevIdx >= 0 && prevIdx < cmbGuard.Items.Count) ? prevIdx : 0;
            };

            btnAddGuard.Click += (s, e) =>
            {
                var fio = (txtGuardFio.Text ?? "").Trim();
                var badge = (txtBadge.Text ?? "").Trim().ToUpperInvariant();
                if (string.IsNullOrEmpty(fio) || string.IsNullOrEmpty(badge))
                {
                    SetStatus("Укажите ФИО и табельный номер сторожа.", true);
                    return;
                }
                if (GarageDbContext.Guards.Any(g => g.BadgeNumber.Equals(badge, StringComparison.OrdinalIgnoreCase)))
                {
                    SetStatus("Сторож с табельным номером " + badge + " уже существует!", true);
                    return;
                }
                var parts = fio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var newGuard = new Guard
                {
                    GuardId = GarageDbContext.Guards.Max(g => g.GuardId) + 1,
                    BadgeNumber = badge,
                    LastName = parts.Length > 0 ? parts[0] : fio,
                    FirstName = parts.Length > 1 ? parts[1] : "",
                    Patronymic = parts.Length > 2 ? parts[2] : "",
                    Phone = (txtGuardPhone.Text ?? "").Trim(),
                    HiredDate = DateTime.Today,
                    IsWorking = true
                };
                GarageDbContext.Guards.Add(newGuard);
                AppSession.AddAudit("guards", "Добавлен сторож " + newGuard.FullName + " (" + newGuard.BadgeNumber + ")");
                load();
                cmbGuard.SelectedIndex = cmbGuard.Items.Count - 1;
                tabs.SelectedTab = tabGuards;
                txtBadge.Text = string.Format("СТ-{0:000}", GarageDbContext.Guards.Count + 1);
                SetStatus("Сторож " + newGuard.FullName + " (" + newGuard.BadgeNumber + ") добавлен в список!");
            };

            btnAddShift.Click += (s, e) =>
            {
                var gi = cmbGuard.SelectedItem as GuardComboItem;
                if (gi == null)
                {
                    SetStatus("Выберите сторожа из выпадающего списка.", true);
                    return;
                }
                short shiftNum = short.Parse(cmbShiftNum.SelectedItem.ToString());
                var newShift = new Shift
                {
                    ShiftId = GarageDbContext.Shifts.Max(x => x.ShiftId) + 1,
                    GuardId = gi.Guard.GuardId,
                    Guard = gi.Guard,
                    ShiftDate = dtpShiftDate.Value.Date,
                    ShiftNum = shiftNum,
                    StatusName = "запланирована"
                };
                GarageDbContext.Shifts.Add(newShift);
                AppSession.AddAudit("shifts", "Запланирована смена № " + newShift.ShiftId + " для сторожа " + gi.Guard.FullName);
                load();
                tabs.SelectedTab = tabShifts;
                SetStatus("Смена № " + newShift.ShiftId + " запланирована для сторожа " + gi.Guard.FullName + ".");
            };

            btnOpen.Click += (s, e) =>
            {
                if (GarageDbContext.Shifts.Any(x => x.StatusName == "открыта"))
                {
                    SetStatus("Правило 2: на шлагбауме уже открыта смена! Новая смена открывается только после закрытия предыдущей.", true);
                    return;
                }
                Shift planned = null;
                if (gridShifts.CurrentRow != null && gridShifts.CurrentRow.Cells["Номер_смены"].Value != null)
                {
                    int sid = Convert.ToInt32(gridShifts.CurrentRow.Cells["Номер_смены"].Value);
                    planned = GarageDbContext.Shifts.FirstOrDefault(x => x.ShiftId == sid && x.StatusName == "запланирована");
                }
                if (planned == null)
                    planned = GarageDbContext.Shifts.FirstOrDefault(x => x.StatusName == "запланирована");
                if (planned == null)
                {
                    SetStatus("Нет запланированной смены для открытия.", true);
                    return;
                }
                planned.StatusName = "открыта";
                planned.ActualStart = DateTime.Now;
                AppSession.AddAudit("shifts", "Открыта дежурная смена № " + planned.ShiftId);
                load();
                SetStatus("Дежурная смена № " + planned.ShiftId + " открыта (" + planned.Guard.FullName + ").");
            };

            btnClose.Click += (s, e) =>
            {
                var open = GarageDbContext.Shifts.FirstOrDefault(x => x.StatusName == "открыта");
                if (open == null)
                {
                    SetStatus("Нет открытой смены для закрытия.", true);
                    return;
                }
                open.StatusName = "закрыта";
                open.ActualEnd = DateTime.Now;
                int present = GarageDbContext.JournalRecords.Count(r => r.Status == "открыта");
                AppSession.AddAudit("shifts", "Закрыта смена № " + open.ShiftId + " (на территории N(t) = " + present + " ТС)");
                load();
                SetStatus("Смена № " + open.ShiftId + " закрыта. Автоматический отчёт: на территории N(t) = " + present + " ТС.");
            };

            load();
            mainArea.Controls.AddRange(new Control[] { btnOpen, btnClose, tabs, cardGuard, cardShift });
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }

        private void BuildReportsView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            mainArea.Controls.Add(new Label { Text = "Формирование отчётности о присутствии ТС на территории (Задача 5, Вых3)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true });

            var openRecs = GarageDbContext.JournalRecords.Where(r => r.Status == "открыта").ToList();
            decimal avg = Calculator.AverageDurationMinutes(GarageDbContext.JournalRecords);

            var lblSummary = new Label
            {
                Text = string.Format("По формуле (2): на территории N(t) = {0} ТС из 150 боксов.   По формуле (3): средняя длительность стоянки Tср = {1:0.0} мин.", openRecs.Count, avg),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(6, 38),
                AutoSize = true
            };

            var grid = new DataGridView
            {
                Location = new Point(6, 68),
                Size = new Size(895, 430),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            grid.DataSource = openRecs.Select((r, idx) => new
            {
                N = idx + 1,
                Госномер = r.Car.PlateNumber,
                Автомобиль = r.Car.BrandName + " " + r.Car.ModelName,
                Арендатор = r.Car.Owner.FullName,
                Бокс = r.Car.BoxNumber,
                Время_въезда = r.EntryTime.ToString("dd.MM.yyyy HH:mm"),
                Текущая_стоянка_мин = Calculator.DurationMinutes(r.EntryTime, null)
            }).ToList();

            var clientBar = new ClientCarsBar(null);
            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].Cells["Госномер"].Value != null)
                {
                    string plate = grid.Rows[e.RowIndex].Cells["Госномер"].Value.ToString();
                    var car = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == plate);
                    if (car != null) clientBar.SelectOwner(car.OwnerId);
                }
            };

            mainArea.Controls.AddRange(new Control[] { lblSummary, grid });
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }

        private void BuildAdminView()
        {
            var container = new Panel { Dock = DockStyle.Fill };
            var mainArea = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

            mainArea.Controls.Add(new Label { Text = "Администрирование и журнал изменений справочников (audit_log)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true });

            var grid = new DataGridView
            {
                Location = new Point(6, 40),
                Size = new Size(895, 460),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            grid.DataSource = GarageDbContext.AuditLog.Select(a => new
            {
                Время = a.OccurredAt.ToString("dd.MM.yyyy HH:mm:ss"),
                Пользователь = a.UserName,
                Действие = a.ActionText
            }).ToList();

            var clientBar = new ClientCarsBar(null);

            mainArea.Controls.Add(grid);
            container.Controls.Add(mainArea);
            container.Controls.Add(clientBar.Root);
            _contentHost.Controls.Add(container);
        }
    }
}
