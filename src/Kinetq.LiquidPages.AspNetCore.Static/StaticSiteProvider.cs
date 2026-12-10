using AspNetStatic;

namespace Kinetq.LiquidPages.AspNetCore.Static
{
    public class LiquidPagesStaticResourcesInfoProvider : StaticResourcesInfoProviderBase
    {
        public LiquidPagesStaticResourcesInfoProvider(
            Func<LiquidPagesStaticResourcesInfoProvider, Task> configure,
            string? defaultFileName = default,
            string? defaultFileExtension = default,
            IEnumerable<string>? defaultFileExclusions = default)
            : base()
        {
            if (defaultFileName is not null) SetDefaultFileName(defaultFileName);
            if (defaultFileExtension is not null) SetDefaultFileExtension(defaultFileExtension);
            if (defaultFileExclusions is not null) SetDefaultFileExclusions(defaultFileExclusions.ToArray());

            configure(this).GetAwaiter().GetResult();
        }

        public new LiquidPagesStaticResourcesInfoProvider SetDefaultFileName(string name)
        {
            base.SetDefaultFileName(name);
            return this;
        }

        public new LiquidPagesStaticResourcesInfoProvider SetDefaultFileExtension(string extension)
        {
            base.SetDefaultFileExtension(extension);
            return this;
        }

        public new LiquidPagesStaticResourcesInfoProvider SetDefaultFileExclusions(string[] newExclusions)
        {
            base.SetDefaultFileExclusions(newExclusions);
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(PageResource page)
        {
            this.resources.Add(page);
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(IEnumerable<PageResource> pages)
        {
            this.resources.AddRange(pages.Where(p => p is not null));
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(CssResource resource)
        {
            this.resources.Add(resource);
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(IEnumerable<CssResource> resources)
        {
            this.resources.AddRange(resources.Where(r => r is not null));
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(JsResource resource)
        {
            this.resources.Add(resource);
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(IEnumerable<JsResource> resources)
        {
            this.resources.AddRange(resources.Where(r => r is not null));
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(BinResource resource)
        {
            this.resources.Add(resource);
            return this;
        }

        public LiquidPagesStaticResourcesInfoProvider Add(IEnumerable<BinResource> resources)
        {
            this.resources.AddRange(resources.Where(r => r is not null));
            return this;
        }
    }
}
