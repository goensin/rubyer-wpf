using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rubyer.Commons;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace RubyerDemo.ViewModels
{
    /// <summary>
    /// 属性网格演示
    /// </summary>
    public partial class PropertyGridViewModel : ObservableObject
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PropertyGridViewModel"/> class.
        /// </summary>
        public PropertyGridViewModel()
        {
            SelectedObject = new PropertyGridSampleObject();
            DictionaryObject = new Dictionary<string, object>
            {
                ["Title"] = "字典配置",
                ["RetryCount"] = 3,
                ["TimeoutSeconds"] = 12.5,
                ["UseCache"] = true,
                ["CreatedAt"] = new DateTime(2026, 1, 15, 9, 30, 0),
                ["ThemeColor"] = Color.FromRgb(0x4C, 0xAF, 0x50),
                ["Gender"] = Gender.Male,
                ["Tags"] = new[] { "Dictionary", "WPF" },
                ["Address"] = new PropertyGridAddress { City = "北京", Street = "海淀区" },
                ["Nested"] = new Dictionary<string, object>
                {
                    ["Endpoint"] = "https://example.com",
                    ["Port"] = 443,
                },
                ["EmptyNote"] = null,
            };
            ShowCategories = true;
        }

        /// <summary>
        /// 编辑对象
        /// </summary>
        [ObservableProperty]
        private PropertyGridSampleObject selectedObject;

        /// <summary>
        /// 字典编辑对象
        /// </summary>
        [ObservableProperty]
        private Dictionary<string, object> dictionaryObject;

        /// <summary>
        /// 显示分类
        /// </summary>
        [ObservableProperty]
        private bool showCategories;

        /// <summary>
        /// 只读
        /// </summary>
        [ObservableProperty]
        private bool isReadOnly;

        /// <summary>
        /// 最近一次修改
        /// </summary>
        [ObservableProperty]
        private string lastChange = "尚未修改";

        /// <summary>
        /// 外部修改姓名，用于验证属性网格会同步刷新
        /// </summary>
        [RelayCommand]
        private void Rename()
        {
            SelectedObject.Name = "Rubyer " + DateTime.Now.ToString("HH:mm:ss");
        }
    }

    /// <summary>
    /// 属性网格示例对象
    /// </summary>
    public class PropertyGridSampleObject : INotifyPropertyChanged
    {
        private string _name = "Rubyer";
        private int _age = 18;
        private bool? _isEnabled = true;
        private Gender _gender = Gender.Unknown;
        private DateTime _birthday = new DateTime(2020, 1, 1);
        private Color _themeColor = Color.FromRgb(0x21, 0x96, 0xF3);
        private SolidColorBrush _accentBrush = new SolidColorBrush(Color.FromRgb(0x0B, 0xA3, 0x61));
        private HorizontalAlignment _alignment = HorizontalAlignment.Left;
        private Thickness _padding = new Thickness(8);
        private string _remark = "可编辑备注";
        private PropertyGridAddress _address = new PropertyGridAddress();

        /// <summary>
        /// 属性改变
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// 编号
        /// </summary>
        [Category("基本信息")]
        [DisplayName("编号")]
        [Description("只读编号")]
        [ReadOnly(true)]
        public string Id { get; } = "PG-001";

        /// <summary>
        /// 姓名
        /// </summary>
        [Category("基本信息")]
        [DisplayName("姓名")]
        [Description("显示在界面上的名称")]
        public string Name
        {
            get => _name;
            set => Set(ref _name, value, nameof(Name), nameof(Summary));
        }

        /// <summary>
        /// 年龄
        /// </summary>
        [Category("基本信息")]
        [DisplayName("年龄")]
        public int Age
        {
            get => _age;
            set => Set(ref _age, value, nameof(Age), nameof(Summary));
        }

        /// <summary>
        /// 性别
        /// </summary>
        [Category("基本信息")]
        [DisplayName("性别")]
        public Gender Gender
        {
            get => _gender;
            set => Set(ref _gender, value);
        }

        /// <summary>
        /// 生日
        /// </summary>
        [Category("基本信息")]
        [DisplayName("生日")]
        public DateTime Birthday
        {
            get => _birthday;
            set => Set(ref _birthday, value);
        }

        /// <summary>
        /// 启用
        /// </summary>
        [Category("状态")]
        [DisplayName("启用")]
        [Description("可空布尔，支持三态")]
        public bool? IsEnabled
        {
            get => _isEnabled;
            set => Set(ref _isEnabled, value);
        }

        /// <summary>
        /// 简介
        /// </summary>
        [Category("状态")]
        [DisplayName("简介")]
        [ReadOnly(true)]
        public string Summary => $"{Name} / {Age}";

        /// <summary>
        /// 主题色
        /// </summary>
        [Category("外观")]
        [DisplayName("主题色")]
        public Color ThemeColor
        {
            get => _themeColor;
            set => Set(ref _themeColor, value);
        }

        /// <summary>
        /// 强调色
        /// </summary>
        [Category("外观")]
        [DisplayName("强调色")]
        public SolidColorBrush AccentBrush
        {
            get => _accentBrush;
            set => Set(ref _accentBrush, value);
        }

        /// <summary>
        /// 对齐
        /// </summary>
        [Category("外观")]
        [DisplayName("水平对齐")]
        public HorizontalAlignment Alignment
        {
            get => _alignment;
            set => Set(ref _alignment, value);
        }

        /// <summary>
        /// 内边距
        /// </summary>
        [Category("外观")]
        [DisplayName("内边距")]
        [Description("支持 Thickness 文本，例如 8 或 4,8")]
        public Thickness Padding
        {
            get => _padding;
            set => Set(ref _padding, value);
        }

        /// <summary>
        /// 分数数组
        /// </summary>
        [Category("数组")]
        [DisplayName("分数")]
        public int[] Scores { get; set; } = new[] { 86, 92, 78 };

        /// <summary>
        /// 标签数组
        /// </summary>
        [Category("数组")]
        [DisplayName("标签")]
        public string[] Tags { get; set; } = new[] { "WPF", "Rubyer" };

        /// <summary>
        /// 权限数组
        /// </summary>
        [Category("数组")]
        [DisplayName("性别选项")]
        public Gender[] GenderOptions { get; set; } = new[] { Gender.Unknown, Gender.Female };

        /// <summary>
        /// 地址数组
        /// </summary>
        [Category("数组")]
        [DisplayName("地址列表")]
        public PropertyGridAddress[] Addresses { get; set; } = new[]
        {
            new PropertyGridAddress { City = "杭州", Street = "西湖区" },
            new PropertyGridAddress { City = "上海", Street = "浦东新区" },
        };

        /// <summary>
        /// 可编辑列表
        /// </summary>
        [Category("数组")]
        [DisplayName("联系人列表")]
        public ObservableCollection<string> Contacts { get; } = new ObservableCollection<string> { "张三", "李四" };

        /// <summary>
        /// 只读序列
        /// </summary>
        [Category("数组")]
        [DisplayName("只读编号")]
        public IEnumerable<int> ReadOnlyNumbers { get; } = new List<int> { 1, 2, 3 };

        /// <summary>
        /// 扩展字典
        /// </summary>
        [Category("字典")]
        [DisplayName("扩展属性")]
        [Description("Dictionary<string, object> 支持直接展开并按值类型生成编辑器")]
        public Dictionary<string, object> Extra { get; } = new Dictionary<string, object>
        {
            ["Label"] = "Rubyer",
            ["Count"] = 10,
            ["Ratio"] = 0.85,
            ["Visible"] = true,
            ["UpdateTime"] = new DateTime(2026, 6, 1),
            ["Highlight"] = Color.FromRgb(0xFF, 0x98, 0x00),
            ["Role"] = Gender.Female,
            ["Items"] = new[] { "A", "B" },
            ["Address"] = new PropertyGridAddress { City = "深圳", Street = "南山区" },
            ["SubDict"] = new Dictionary<string, object>
            {
                ["Key1"] = "Value1",
                ["Key2"] = 200,
            },
            ["NullableValue"] = null,
        };

        /// <summary>
        /// 只读字典
        /// </summary>
        [Category("字典")]
        [DisplayName("只读字典")]
        [Description("IReadOnlyDictionary 只读展示")]
        public IReadOnlyDictionary<string, string> ReadOnlyOptions { get; } = new Dictionary<string, string>
        {
            ["Env"] = "Production",
            ["Region"] = "cn-east",
        };

        /// <summary>
        /// 地址
        /// </summary>
        [Category("地址")]
        [DisplayName("联系地址")]
        [Description("复杂对象会展开为嵌套属性网格")]
        public PropertyGridAddress Address
        {
            get => _address;
            set => Set(ref _address, value);
        }

        /// <summary>
        /// 备注
        /// </summary>
        [DisplayName("备注")]
        [Description("未指定分类时归入杂项")]
        public string Remark
        {
            get => _remark;
            set => Set(ref _remark, value);
        }

        /// <summary>
        /// 隐藏属性
        /// </summary>
        [Browsable(false)]
        public string Hidden { get; set; } = "不会显示";

        private void Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null, string extraPropertyName = null)
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            if (!string.IsNullOrEmpty(extraPropertyName))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(extraPropertyName));
            }
        }
    }

    /// <summary>
    /// 嵌套地址
    /// </summary>
    public class PropertyGridAddress : INotifyPropertyChanged
    {
        private string _city = "杭州";
        private string _street = "西湖区";

        /// <summary>
        /// 属性改变
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// 城市
        /// </summary>
        [DisplayName("城市")]
        [Description("所在城市")]
        public string City
        {
            get => _city;
            set
            {
                if (_city == value)
                {
                    return;
                }

                _city = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(City)));
            }
        }

        /// <summary>
        /// 街道
        /// </summary>
        [DisplayName("街道")]
        public string Street
        {
            get => _street;
            set
            {
                if (_street == value)
                {
                    return;
                }

                _street = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Street)));
            }
        }
    }

    /// <summary>
    /// 性别
    /// </summary>
    [TypeConverter(typeof(EnumDescriptionConverter))]
    public enum Gender
    {
        /// <summary>
        /// 未知
        /// </summary>
        [Description("未知")]
        Unknown,

        /// <summary>
        /// 男
        /// </summary>
        [Description("男")]
        Male,

        /// <summary>
        /// 女
        /// </summary>
        [Description("女")]
        Female,
    }
}
