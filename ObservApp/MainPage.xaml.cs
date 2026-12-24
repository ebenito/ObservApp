namespace ObservApp
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
#if ANDROID
            blazorWebView.BlazorWebViewInitialized += (_, e) =>
            {
                // Desde .NET 11 (targetSdk 37) el WebView aplica el tamaño de fuente del sistema al texto
                // (p. ej. 150 %). La UI está maquetada para el 100 % y con más se desborda a lo ancho,
                // así que se fija el zoom de texto como en las versiones anteriores.
                e.WebView.Settings.TextZoom = 100;
            };
#endif
        }
    }
}
