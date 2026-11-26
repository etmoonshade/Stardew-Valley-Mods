using System;
using StardewModdingAPI;

namespace BulkProcessing.Framework
{
    /// <summary>
    /// The part of Generic Mod Config Menu's API this mod uses.
    /// </summary>
    /// <remarks>
    /// Declared here rather than referenced, which is the normal way to talk to an optional
    /// mod: SMAPI builds a proxy at runtime, so GMCM not being installed costs nothing and
    /// throws nothing.
    ///
    /// The two methods that matter are AddPage and AddPageLink. Content Patcher's GMCM
    /// bridge does not call them - it has AddSectionTitle, AddParagraph and the option
    /// methods and nothing else - which is why a content pack's config is one long scroll
    /// with headers, and why the submenus in Item Bags are not something the data version
    /// could have copied. AddParagraph is in the same position: CP has no ConfigSchema field
    /// that feeds it, so free text between options is not expressible there either.
    /// </remarks>
    public interface IGenericModConfigMenuApi
    {
        /*********
        ** Registration
        *********/
        void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

        /*********
        ** Structure
        *********/
        void AddSectionTitle(IManifest mod, Func<string> text, Func<string> tooltip = null);

        void AddParagraph(IManifest mod, Func<string> text);

        /// <summary>Start a sub-page. Everything added after this belongs to it, until the
        /// next AddPage.</summary>
        void AddPage(IManifest mod, string pageId, Func<string> pageTitle = null);

        /// <summary>A clickable link to a sub-page.</summary>
        void AddPageLink(IManifest mod, string pageId, Func<string> text, Func<string> tooltip = null);

        /*********
        ** Options
        *********/
        void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string> tooltip = null, string fieldId = null);

        void AddNumberOption(IManifest mod, Func<float> getValue, Action<float> setValue, Func<string> name, Func<string> tooltip = null, float? min = null, float? max = null, float? interval = null, Func<float, string> formatValue = null, string fieldId = null);

        void AddTextOption(IManifest mod, Func<string> getValue, Action<string> setValue, Func<string> name, Func<string> tooltip = null, string[] allowedValues = null, Func<string, string> formatAllowedValue = null, string fieldId = null);
    }
}
