using Nova.paginas;
using Nova.Service;

namespace Nova
{
    public partial class App : Application
    {
        // La App recibe el servicio (MAUI se lo da gratis)
        public App(ApiService service)
        {
            InitializeComponent();

            // SIEMPRE inicia en el Login (NewPage1).
            // Al hacer esto, App.xaml.cs deja de depender de cómo sea el Home.
            MainPage = new NavigationPage(new NewPage1(service));
        }
    }
}