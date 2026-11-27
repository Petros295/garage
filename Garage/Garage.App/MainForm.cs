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

        private class OwnerComboItem
        {
            public Owner Owner { get; set; }
            public override string ToString()
            {
                return string.Format("{0} (бокс № {1}, сектор {2})", Owner.FullName, Owner.BoxNumber, Owner.Sector);
            }
        }

        public MainForm()
        {
            Text = "ПС «Автомобильный гараж» · ГСК на 150 боксов";
            Size = new Size(1160, 720);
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

            var navPanel = new Panel { Dock = DockStyle.Left, Width = 205, BackColor = Color.White };
            _navList = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11),
                BorderStyle = BorderStyle.None,
                ItemHeight = 32
            };

            if (AppSession.RoleName == "председательГСК")
                _navList.Items.AddRange(new object[] { "КПП", "Журнал", "Владельцы и автомобили", "Сторожа и смены", "Отчёты", "Администрирование" });
            else
                _navList.Items.AddRange(new object[] { "КПП", "Журнал", "Сторожа и смены", "Отчёты" });

            _navList.SelectedIndexChanged += (s, e) => ShowSection(_navList.SelectedItem as string);
            navPanel.Controls.Add(_navList);

            _contentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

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
            if (section == "КПП") BuildKppView();
            else if (section == "Журнал") BuildJournalView();
            else if (section == "Владельцы и автомобили") BuildOwnersCarsView();
            else if (section == "Сторожа и смены") BuildShiftsView();
            else if (section == "Отчёты") BuildReportsView();
            else if (section == "Администрирование") BuildAdminView();
        }

        private void BuildKppView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            var title = new Label { Text = "Контрольно-пропускной пункт (КПП) — регистрация проезда", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true };

            var leftCard = new Panel { Location = new Point(10, 40), Size = new Size(420, 520), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            leftCard.Controls.Add(new Label { Text = "Регистрация проезда через КПП (Вх1)", Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(14, 12), AutoSize = true });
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

            var decisionBox = new Panel { Location = new Point(14, 184), Size = new Size(385, 220), BackColor = Color.FromArgb(236, 253, 245), BorderStyle = BorderStyle.FixedSingle };
            var lblDecTitle = new Label { Text = "ПРОЕЗД РАЗРЕШЁН (ВЪЕЗД)", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.FromArgb(6, 95, 70), Location = new Point(12, 12), AutoSize = true };
            var lblDecBody = new Label
            {
                Text = "Госномер ТС: А814КВ193\r\nАвтомобиль: LADA Vesta NG (белый)\r\nВладелец: Петросян Павел Юрьевич\r\nГаражный бокс: № 41 (сектор А)\r\nСтатус допуска: допущен (правила 1–3 выполнены)",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(6, 78, 59),
                Location = new Point(12, 42),
                Size = new Size(360, 165)
            };
            decisionBox.Controls.Add(lblDecTitle);
            decisionBox.Controls.Add(lblDecBody);
            leftCard.Controls.Add(decisionBox);

            var rightCard = new Panel { Location = new Point(445, 40), Size = new Size(455, 520), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var lblRightTitle = new Label { Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(14, 12), AutoSize = true };
            var gridPresent = new DataGridView
            {
                Location = new Point(14, 42),
                Size = new Size(425, 460),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            rightCard.Controls.Add(lblRightTitle);
            rightCard.Controls.Add(gridPresent);

            Action refreshRight = () =>
            {
                var openRecs = GarageDbContext.JournalRecords.Where(r => r.Status == "открыта").OrderByDescending(r => r.EntryTime).ToList();
                lblRightTitle.Text = "Автомобили на территории ГСК в текущий момент: N(t) = " + openRecs.Count;
                gridPresent.DataSource = openRecs.Select(r => new
                {
                    Госномер = r.Car.PlateNumber,
                    Автомобиль = r.Car.BrandName + " " + r.Car.ModelName,
                    Владелец = r.Car.Owner.LastName,
                    Бокс = r.Car.Owner.BoxNumber,
                    Въезд = r.EntryTime.ToString("HH:mm"),
                    Стоянка_мин = Calculator.DurationMinutes(r.EntryTime, null)
                }).ToList();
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
                }
                catch (Exception ex) { SetStatus(ex.Message, true); }
            };

            refreshRight();
            panel.Controls.AddRange(new Control[] { title, leftCard, rightCard });
            _contentHost.Controls.Add(panel);
        }

        private void BuildJournalView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = "Журнал прихода и ухода автомобилей через КПП (Вых2)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true });

            var txtFilter = new TextBox { Location = new Point(10, 42), Width = 220, Font = new Font("Segoe UI", 10) };
            var btnFilter = new Button { Text = "Фильтровать", Location = new Point(240, 40), Size = new Size(110, 28), BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var btnExport = new Button { Text = "Экспорт в CSV / Excel", Location = new Point(360, 40), Size = new Size(160, 28) };

            var grid = new DataGridView
            {
                Location = new Point(10, 78),
                Size = new Size(890, 480),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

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
                        Владелец = r.Car.Owner.FullName + " (бокс " + r.Car.Owner.BoxNumber + ")",
                        Въезд = r.EntryTime.ToString("dd.MM.yyyy HH:mm"),
                        Выезд = r.ExitTime.HasValue ? r.ExitTime.Value.ToString("dd.MM.yyyy HH:mm") : "на территории",
                        Стоянка_мин = Calculator.DurationMinutes(r.EntryTime, r.ExitTime),
                        Сторож = r.EntryShift != null && r.EntryShift.Guard != null ? r.EntryShift.Guard.FullName : "—",
                        Статус = r.Status
                    }).ToList();
                grid.DataSource = list;
            };

            btnFilter.Click += (s, e) => load();
            btnExport.Click += (s, e) =>
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Журнал_проездов_ГСК.csv");
                var sb = new StringBuilder();
                sb.AppendLine("№;Госномер;Автомобиль;Владелец;Бокс;Въезд;Выезд;Стоянка (мин);Статус");
                foreach (var r in GarageDbContext.JournalRecords.OrderByDescending(x => x.RecordId))
                    sb.AppendLine(string.Format("{0};{1};{2} {3};{4};{5};{6:dd.MM.yyyy HH:mm};{7};{8};{9}",
                        r.RecordId, r.Car.PlateNumber, r.Car.BrandName, r.Car.ModelName, r.Car.Owner.FullName, r.Car.Owner.BoxNumber,
                        r.EntryTime, r.ExitTime.HasValue ? r.ExitTime.Value.ToString("dd.MM.yyyy HH:mm") : "на территории",
                        Calculator.DurationMinutes(r.EntryTime, r.ExitTime), r.Status));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                SetStatus("Журнал выгружен на Рабочий стол: " + path);
            };

            load();
            panel.Controls.AddRange(new Control[] { txtFilter, btnFilter, btnExport, grid });
            _contentHost.Controls.Add(panel);
        }

        private void BuildOwnersCarsView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = "Ведение списков владельцев, боксов и автомобилей (Задача 1)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true });

            var tabs = new TabControl { Location = new Point(10, 36), Size = new Size(555, 525), Font = new Font("Segoe UI", 10) };
            var tabCars = new TabPage("Список автомобилей");
            var tabOwners = new TabPage("Список владельцев и боксов");

            var gridCars = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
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
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabOwners.Controls.Add(gridOwners);
            tabs.TabPages.Add(tabCars);
            tabs.TabPages.Add(tabOwners);

            // Правая панель: блок 1 — Привязать авто к ЛЮБОМУ владельцу; блок 2 — Добавить нового владельца
            var cardCar = new Panel { Location = new Point(578, 36), Size = new Size(322, 290), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardCar.Controls.Add(new Label { Text = "1. Привязать автомобиль к владельцу", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 10), AutoSize = true });

            cardCar.Controls.Add(new Label { Text = "Выберите владельца бокса:", Location = new Point(12, 36), AutoSize = true });
            var cmbOwner = new ComboBox { Location = new Point(12, 55), Width = 295, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };

            cardCar.Controls.Add(new Label { Text = "Госномер (формат А123ВС93):", Location = new Point(12, 86), AutoSize = true });
            var txtPlate = new TextBox { Text = "У814КВ193", Location = new Point(12, 105), Width = 160, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };

            cardCar.Controls.Add(new Label { Text = "Допуск:", Location = new Point(182, 86), AutoSize = true });
            var cmbStatus = new ComboBox { Location = new Point(182, 105), Width = 125, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
            cmbStatus.Items.AddRange(new object[] { "допущен", "запрещён" });
            cmbStatus.SelectedIndex = 0;

            cardCar.Controls.Add(new Label { Text = "Марка и модель:", Location = new Point(12, 138), AutoSize = true });
            var txtBrand = new TextBox { Text = "LADA Vesta NG", Location = new Point(12, 157), Width = 185, Font = new Font("Segoe UI", 10) };

            cardCar.Controls.Add(new Label { Text = "Цвет:", Location = new Point(207, 138), AutoSize = true });
            var txtColor = new TextBox { Text = "белый", Location = new Point(207, 157), Width = 100, Font = new Font("Segoe UI", 10) };

            var chkCustom = new CheckBox { Text = "Нестандартный госномер (ТЗ, п. 3.8)", Location = new Point(12, 190), AutoSize = true };
            var btnSaveCar = new Button { Text = "Проверить и сохранить авто", BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 220), Size = new Size(295, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

            cardCar.Controls.AddRange(new Control[] { cmbOwner, txtPlate, cmbStatus, txtBrand, txtColor, chkCustom, btnSaveCar });

            // Карточка 2: Добавить нового владельца и бокс
            var cardOwner = new Panel { Location = new Point(578, 336), Size = new Size(322, 225), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            cardOwner.Controls.Add(new Label { Text = "2. Новый владелец гаражного бокса", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 10), AutoSize = true });

            cardOwner.Controls.Add(new Label { Text = "Фамилия, Имя, Отчество:", Location = new Point(12, 36), AutoSize = true });
            var txtFio = new TextBox { Text = "Кравцов Роман Олегович", Location = new Point(12, 55), Width = 295, Font = new Font("Segoe UI", 9.5f) };

            cardOwner.Controls.Add(new Label { Text = "Телефон:", Location = new Point(12, 86), AutoSize = true });
            var txtPhone = new TextBox { Text = "+79181122334", Location = new Point(12, 105), Width = 150, Font = new Font("Segoe UI", 9.5f) };

            cardOwner.Controls.Add(new Label { Text = "№ бокса:", Location = new Point(172, 86), AutoSize = true });
            var txtBox = new TextBox { Text = "19", Location = new Point(172, 105), Width = 65, Font = new Font("Segoe UI", 9.5f) };

            cardOwner.Controls.Add(new Label { Text = "Сектор:", Location = new Point(247, 86), AutoSize = true });
            var txtSector = new TextBox { Text = "А", Location = new Point(247, 105), Width = 60, Font = new Font("Segoe UI", 9.5f) };

            var btnSaveOwner = new Button { Text = "Добавить владельца в список", BackColor = Color.FromArgb(45, 55, 72), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(12, 145), Size = new Size(295, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            cardOwner.Controls.AddRange(new Control[] { txtFio, txtPhone, txtBox, txtSector, btnSaveOwner });

            Action refreshData = () =>
            {
                int prevIdx = cmbOwner.SelectedIndex;
                cmbOwner.Items.Clear();
                foreach (var ow in GarageDbContext.Owners)
                    cmbOwner.Items.Add(new OwnerComboItem { Owner = ow });
                if (cmbOwner.Items.Count > 0)
                    cmbOwner.SelectedIndex = (prevIdx >= 0 && prevIdx < cmbOwner.Items.Count) ? prevIdx : 0;

                gridCars.DataSource = GarageDbContext.Cars.Select(c => new
                {
                    Госномер = c.PlateNumber,
                    Марка_модель = c.BrandName + " " + c.ModelName,
                    Цвет = c.ColorName,
                    Владелец = c.Owner.FullName + " (бокс " + c.Owner.BoxNumber + ")",
                    Статус = c.StatusName
                }).ToList();

                gridOwners.DataSource = GarageDbContext.Owners.Select(o => new
                {
                    ID = o.OwnerId,
                    ФИО_владельца = o.FullName,
                    Телефон = o.Phone,
                    Бокс = o.BoxNumber,
                    Сектор = o.Sector,
                    Площадь = o.AreaSqm,
                    Активен = o.IsActive ? "да" : "нет"
                }).ToList();
            };

            // При клике на строку владельца во вкладке владельцев автоматически выбираем его в выпадающем списке!
            gridOwners.SelectionChanged += (s, e) =>
            {
                if (gridOwners.CurrentRow != null && gridOwners.CurrentRow.Index >= 0 && gridOwners.CurrentRow.Index < cmbOwner.Items.Count)
                    cmbOwner.SelectedIndex = gridOwners.CurrentRow.Index;
            };

            btnSaveCar.Click += (s, e) =>
            {
                var selectedItem = cmbOwner.SelectedItem as OwnerComboItem;
                if (selectedItem == null)
                {
                    SetStatus("Выберите владельца гаражного бокса из выпадающего списка.", true);
                    return;
                }
                var selectedOwner = selectedItem.Owner;
                var norm = Calculator.NormalizePlate(txtPlate.Text);
                if (!Calculator.IsValidPlate(norm, chkCustom.Checked))
                {
                    SetStatus("Ошибка: госномер «" + txtPlate.Text + "» не соответствует формату А123ВС93 (ТЗ, п. 3.8).", true);
                    return;
                }
                var dup = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == norm);
                if (dup != null)
                {
                    SetStatus("Госномер " + norm + " уже закреплён за владельцем " + dup.Owner.FullName + " (бокс № " + dup.Owner.BoxNumber + ").", true);
                    return;
                }
                var parts = (txtBrand.Text ?? "LADA Vesta").Trim().Split(new[] { ' ' }, 2);
                var statusStr = cmbStatus.SelectedItem != null ? cmbStatus.SelectedItem.ToString() : "допущен";
                var newCar = new Car
                {
                    CarId = GarageDbContext.Cars.Max(x => x.CarId) + 1,
                    PlateNumber = norm,
                    OwnerId = selectedOwner.OwnerId,
                    Owner = selectedOwner,
                    BrandName = parts[0],
                    ModelName = parts.Length > 1 ? parts[1] : "",
                    ColorName = (txtColor.Text ?? "белый").Trim(),
                    StatusName = statusStr,
                    IsCustomPlate = chkCustom.Checked,
                    RegisteredAt = DateTime.Today
                };
                GarageDbContext.Cars.Add(newCar);
                AppSession.AddAudit("cars", "Сохранён автомобиль " + norm + " за владельцем " + selectedOwner.LastName + " (бокс № " + selectedOwner.BoxNumber + ")");
                refreshData();
                SetStatus("Автомобиль " + norm + " успешно привязан к владельцу: " + selectedOwner.FullName + " (бокс № " + selectedOwner.BoxNumber + ").");
            };

            btnSaveOwner.Click += (s, e) =>
            {
                var fio = (txtFio.Text ?? "").Trim();
                var box = (txtBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(fio) || string.IsNullOrEmpty(box))
                {
                    SetStatus("Укажите ФИО владельца и номер гаражного бокса.", true);
                    return;
                }
                if (GarageDbContext.Owners.Any(o => o.BoxNumber.Equals(box, StringComparison.OrdinalIgnoreCase)))
                {
                    SetStatus("Гаражный бокс № " + box + " уже закреплён за другим владельцем!", true);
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
                    BoxNumber = box,
                    Sector = string.IsNullOrWhiteSpace(txtSector.Text) ? "А" : txtSector.Text.Trim(),
                    AreaSqm = 18.0m,
                    JoinedDate = DateTime.Today,
                    IsActive = true
                };
                GarageDbContext.Owners.Add(newOwner);
                AppSession.AddAudit("owners", "Добавлен владелец " + newOwner.FullName + ", бокс № " + newOwner.BoxNumber);
                refreshData();
                cmbOwner.SelectedIndex = cmbOwner.Items.Count - 1;
                SetStatus("Владелец " + newOwner.FullName + " (бокс № " + newOwner.BoxNumber + ") добавлен и выбран в списке!");
            };

            refreshData();
            panel.Controls.AddRange(new Control[] { tabs, cardCar, cardOwner });
            _contentHost.Controls.Add(panel);
        }

        private void BuildShiftsView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = "Учёт дежурств сторожей КПП и график смен (Задача 4)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true });

            var btnOpen = new Button { Text = "Открыть выбранную смену", Location = new Point(10, 40), Size = new Size(200, 30), BackColor = Color.FromArgb(29, 99, 184), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var btnClose = new Button { Text = "Закрыть текущую смену", Location = new Point(220, 40), Size = new Size(200, 30) };

            var grid = new DataGridView
            {
                Location = new Point(10, 80),
                Size = new Size(890, 480),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            Action load = () =>
            {
                grid.DataSource = GarageDbContext.Shifts.Select(s => new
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
            };

            btnOpen.Click += (s, e) =>
            {
                if (GarageDbContext.Shifts.Any(x => x.StatusName == "открыта"))
                {
                    SetStatus("Правило 2: на КПП уже открыта смена! Новая смена открывается только после закрытия предыдущей.", true);
                    return;
                }
                var planned = GarageDbContext.Shifts.FirstOrDefault(x => x.StatusName == "запланирована");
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
            panel.Controls.AddRange(new Control[] { btnOpen, btnClose, grid });
            _contentHost.Controls.Add(panel);
        }

        private void BuildReportsView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = "Формирование отчётности о присутствии ТС на территории (Задача 5, Вых3)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true });

            var openRecs = GarageDbContext.JournalRecords.Where(r => r.Status == "открыта").ToList();
            decimal avg = Calculator.AverageDurationMinutes(GarageDbContext.JournalRecords);

            var lblSummary = new Label
            {
                Text = string.Format("По формуле (2): на территории N(t) = {0} ТС из 150 боксов.   По формуле (3): средняя длительность стоянки Tср = {1:0.0} мин.", openRecs.Count, avg),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(10, 40),
                AutoSize = true
            };

            var grid = new DataGridView
            {
                Location = new Point(10, 72),
                Size = new Size(890, 480),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            grid.DataSource = openRecs.Select((r, idx) => new
            {
                N = idx + 1,
                Госномер = r.Car.PlateNumber,
                Автомобиль = r.Car.BrandName + " " + r.Car.ModelName,
                Владелец = r.Car.Owner.FullName,
                Бокс = r.Car.Owner.BoxNumber,
                Время_въезда = r.EntryTime.ToString("dd.MM.yyyy HH:mm"),
                Текущая_стоянка_мин = Calculator.DurationMinutes(r.EntryTime, null)
            }).ToList();

            panel.Controls.AddRange(new Control[] { lblSummary, grid });
            _contentHost.Controls.Add(panel);
        }

        private void BuildAdminView()
        {
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(new Label { Text = "Администрирование и журнал изменений справочников (audit_log)", Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(10, 5), AutoSize = true });

            var grid = new DataGridView
            {
                Location = new Point(10, 42),
                Size = new Size(890, 515),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            grid.DataSource = GarageDbContext.AuditLog.Select(a => new
            {
                Время = a.OccurredAt.ToString("dd.MM.yyyy HH:mm:ss"),
                Пользователь = a.UserName,
                Таблица = a.EntityName,
                Действие = a.ActionText
            }).ToList();

            panel.Controls.Add(grid);
            _contentHost.Controls.Add(panel);
        }
    }
}
