using System.Globalization;

using DARabbitMQ.Common.Definitions.Customizations;

using WPF_Core.Entities;

namespace EventViewer.Views.DARabbitMQ.Entities
{
    /// <summary>
    /// Editable constant or type defined by hand in the "Missing definitions" popup (design document §6.6): a
    /// constant has a value, a type has a base type and an optional length (e.g. ALPHA = char[32]).
    /// </summary>
    public class ManualDefinitionEntity : NotifyerPropertyChangedBase
    {
        private ManualDefinitionKind _kind;
        private string _name;
        private string _baseType;
        private string _lengthText;
        private string _valueText;

        public ManualDefinitionKind Kind
        {
            get => _kind;
            set
            {
                SetProperty(ref _kind, value);
                NotifyPropertyChanged(nameof(IsType));
                NotifyPropertyChanged(nameof(IsConstant));
            }
        }

        public bool IsType => Kind == ManualDefinitionKind.Type;

        public bool IsConstant => Kind == ManualDefinitionKind.Constant;

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string BaseType
        {
            get => _baseType;
            set => SetProperty(ref _baseType, value);
        }

        /// <summary>
        /// Array length of a type, empty for a scalar.
        /// </summary>
        public string LengthText
        {
            get => _lengthText;
            set => SetProperty(ref _lengthText, value);
        }

        /// <summary>
        /// Value of a constant.
        /// </summary>
        public string ValueText
        {
            get => _valueText;
            set => SetProperty(ref _valueText, value);
        }

        public static ManualDefinitionEntity FromModel(ManualDefinition model)
        {
            return new ManualDefinitionEntity
            {
                Kind = model.Kind,
                Name = model.Name,
                BaseType = model.BaseType,
                LengthText = model.Length.HasValue ? model.Length.Value.ToString(CultureInfo.InvariantCulture) : null,
                ValueText = model.Value.HasValue ? model.Value.Value.ToString(CultureInfo.InvariantCulture) : null
            };
        }

        /// <summary>
        /// Converts the row; returns null and an error when it is not valid.
        /// </summary>
        public ManualDefinition ToModel(out string error)
        {
            error = null;
            string name = Name == null ? null : Name.Trim();
            if (string.IsNullOrEmpty(name))
            {
                error = "A manual definition has no name.";
                return null;
            }

            var model = new ManualDefinition { Kind = Kind, Name = name };
            if (Kind == ManualDefinitionKind.Constant)
            {
                long value;
                if (!long.TryParse((ValueText ?? string.Empty).Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out value))
                {
                    error = string.Format("The constant {0} needs an integer value.", name);
                    return null;
                }
                model.Value = value;
                return model;
            }

            if (string.IsNullOrWhiteSpace(BaseType))
            {
                error = string.Format("The type {0} needs a base type (e.g. char).", name);
                return null;
            }
            model.BaseType = BaseType.Trim();
            if (!string.IsNullOrWhiteSpace(LengthText))
            {
                int length;
                if (!int.TryParse(LengthText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out length) ||
                    length <= 0)
                {
                    error = string.Format("The length of the type {0} must be a positive integer.", name);
                    return null;
                }
                model.Length = length;
            }
            return model;
        }
    }
}
