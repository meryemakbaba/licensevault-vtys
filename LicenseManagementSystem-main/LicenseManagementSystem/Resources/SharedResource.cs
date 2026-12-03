using Microsoft.Extensions.Localization;

// Bu iki assembly attribute, ResourceManagerStringLocalizerFactory'ye
// kaynakların tam olarak nerede olduğunu ve kök namespace'in ne olduğunu söyler.
// Bunlar olmadan factory embedded resource adını yanlış hesaplayabilir.
[assembly: ResourceLocation("Resources")]
[assembly: RootNamespace("LicenseManagementSystem")]

namespace LicenseManagementSystem
{
    /// <summary>
    /// Marker class — paylaşılan .resx kaynaklarına bağlayıcı görevi görür.
    /// Namespace KESİNLİKLE kök namespace olmalı (LicenseManagementSystem),
    /// yoksa resource yolu "Resources/Resources/SharedResource.resx" olarak hesaplanır.
    /// </summary>
    public class SharedResource { }
}
