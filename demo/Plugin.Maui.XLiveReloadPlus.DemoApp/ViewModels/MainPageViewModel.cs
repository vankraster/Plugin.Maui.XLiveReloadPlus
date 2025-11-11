using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Plugin.Maui.XLiveReloadPlus.DemoApp.ViewModels
{
    public partial class MainPageViewModel : ObservableObject
    {
        private string privateTest = "a";
        public string PublicTest = "B";


        [ObservableProperty]
        private int counter = 0;

        [RelayCommand(AllowConcurrentExecutions = false)]
        public async Task Test()
        {
            Counter+=100;
            privateTest = "change";
            PublicTest = "HHHH";
        }

         
    }
}
