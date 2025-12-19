using StromaAnalysis.Core;
using StromaAnalysis.Models;

namespace StromaAnalysis.ViewModels
{
    public class SelectableRoleViewModel : ObservableObject
    {
        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public Role Role { get; }

        public string RoleName => Role.RoleName;
        public int RoleID => Role.RoleID;

        public SelectableRoleViewModel(Role role)
        {
            Role = role;
        }
    }
}