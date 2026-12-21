using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DeadCodeScanner.Tests;

[TestClass]
public class ReachabilityAnalyzerTests {
    [TestMethod]
    public void Analyze_MethodCalledFromMain_IsLive_UncalledMethod_IsDead() {
        string prodSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {
        LiveHelper();
    }
    public static void LiveHelper() {}
    public static void DeadHelper() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "LiveHelper"), "LiveHelper should be marked Live");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadHelper"), "DeadHelper should be marked Dead");
    }

    [TestMethod]
    public void Analyze_DeadMethodClusterCalledByTests_IdentifiesZombieIslandWithLifeSupportTests() {
        string prodSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {}
}
public class ZombieService {
    public static void ZombieRoot() {
        ZombieChild();
    }
    public static void ZombieChild() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var prodRef = prodCompilation.ToMetadataReference();

        string testSource = @"
namespace PlayMore35.Tests;
public class ServiceTests {
    public void TestZombieRoot() {
        PlayMore35.ZombieService.ZombieRoot();
    }
}
";
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", testSource, new[] { prodRef });

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.HasCount(1, result.ZombieIslands, "Should detect 1 zombie island");
        var island = result.ZombieIslands[0];
        Assert.IsTrue(island.Roots.Any(r => r.Name == "ZombieRoot"), "ZombieRoot should be the island root");
        Assert.IsTrue(island.Cascade.Any(c => c.Name == "ZombieChild"), "ZombieChild should be in cascade");
        Assert.IsTrue(island.LifeSupportTests.Any(t => t.Name == "TestZombieRoot"), "TestZombieRoot should be listed in life support");
    }

    [TestMethod]
    public void Analyze_EventSubscriptionAndOverrides_RecognizedAsTrueRoots() {
        string prodSource = @"
using System;

namespace PlayMore35;

public class MockForm {
    public MockForm() {
        InitializeComponent();
    }

    private void InitializeComponent() {
        WireEvent(OnButtonClicked);
    }

    private void WireEvent(Action action) {
        action();
    }

    private void OnButtonClicked() {
        LiveFromEventHandler();
    }

    public static void LiveFromEventHandler() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "LiveFromEventHandler"), "Method called from event handler should be Live");
    }

    [TestMethod]
    public void Analyze_InterfaceCallAndPropertyAccess_ResolvesImplementationAsLive() {
        string prodSource = @"
namespace PlayMore35;

public interface IService {
    string Name { get; }
    void DoWork();
}

public class RealService : IService {
    public string Name => ""Real"";
    public void DoWork() {
        LiveHelper();
    }
    private void LiveHelper() {}
}

public class Program {
    public static void Main() {
        IService s = new RealService();
        var n = s.Name;
        s.DoWork();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "DoWork"), "RealService.DoWork should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "LiveHelper"), "LiveHelper should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "get_Name"), "get_Name should be Live");
    }

    [TestMethod]
    public void Analyze_IsolatedDeadMethodWithoutTests_IsNotClassifiedAsZombieIsland() {
        string prodSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {}
}
public class LonelyService {
    public static void CompletelyUnused() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.HasCount(0, result.ZombieIslands, "Completely unreferenced method should not be a ZombieIsland");
        Assert.HasCount(1, result.IsolatedDeadMethods, "Completely unreferenced method should be in IsolatedDeadMethods");
    }

    [TestMethod]
    public void Analyze_DeadPropertyReferencedByTest_IsClassifiedAsZombieIsland() {
        string prodSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {}
}
public class LonelyControl {
    public string TestHelper => ""text"";
}
";
        string testSource = @"
namespace PlayMore35.Tests;
public class ControlTests {
    public void Verify() {
        var c = new LonelyControl();
        var t = c.TestHelper;
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var prodRef = prodCompilation.ToMetadataReference();
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", testSource, new[] { prodRef });

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.HasCount(1, result.ZombieIslands);
        Assert.IsTrue(result.ZombieIslands[0].LifeSupportTests.Any(t => t.Name == "Verify"));
    }

    [TestMethod]
    public void Analyze_ExtensionMethodInvocation_ResolvesDeclaringMethodAsLive() {
        string prodSource = @"
namespace PlayMore35;

public class Target {
}

public static class TargetExtensions {
    public static Target Initialize(this Target target) {
        DownstreamWork();
        return target;
    }

    private static void DownstreamWork() {}
}

public class Program {
    public static void Main() {
        var t = new Target().Initialize();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "Initialize"), "TargetExtensions.Initialize should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "DownstreamWork"), "DownstreamWork should be Live");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "Initialize"), "Initialize should not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "DownstreamWork"), "DownstreamWork should not be Dead");
    }

    [TestMethod]
    public void Analyze_ConstructorInitializer_ResolvesChainedConstructorAsLive() {
        string prodSource = @"
namespace PlayMore35;

public class ChainedClass {
    public ChainedClass() : this(42) {}
    public ChainedClass(int val) {
        DownstreamFromChained();
    }
    private static void DownstreamFromChained() {}
}

public class Program {
    public static void Main() {
        var c = new ChainedClass();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == ".ctor" && m.ContainingType.EndsWith("ChainedClass")), "Chained constructor should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "DownstreamFromChained"), "Method called by chained constructor should be Live");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "DownstreamFromChained"), "DownstreamFromChained should not be Dead");
    }

    [TestMethod]
    public void Analyze_StaticFieldInitializer_RecordsCallEdgeAndMarksTargetAsLiveWhenClassInitialized() {
        string prodSource = @"
namespace PlayMore35;

public class AttackMatcher {
    public static readonly AttackMatcher ALL_EXCEPT_OFF_HAND = new AttackMatcher().NonOffHandAttack();
    public AttackMatcher() {}
    public AttackMatcher NonOffHandAttack() {
        Helper();
        return this;
    }
    private void Helper() {}
}

public class Program {
    public static void Main() {
        var a = new AttackMatcher();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "NonOffHandAttack"), "NonOffHandAttack should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "Helper"), "Helper should be Live");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "NonOffHandAttack"), "NonOffHandAttack should not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "Helper"), "Helper should not be Dead");
    }

    [TestMethod]
    public void Analyze_StaticFieldInitializerChains_ResolvesAllChainedMethodsAsLive() {
        string prodSource = @"
namespace PlayMore35;

public class Target {
    public static readonly Target INSTANCE = new Target().StepOne().StepTwo();
    public Target StepOne() => this;
    public Target StepTwo() => this;
}

public class Program {
    public static void Main() {
        var t = new Target();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "StepOne"), "StepOne should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "StepTwo"), "StepTwo should be Live");
    }

    [TestMethod]
    public void Analyze_InstanceFieldInitializer_RecordsCallEdgeAndMarksTargetAsLiveWhenInstantiated() {
        string prodSource = @"
namespace PlayMore35;

public class Service {
    private Helper _h = new Helper().Init();
}

public class Helper {
    public Helper Init() => this;
}

public class Program {
    public static void Main() {
        var s = new Service();
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "Init"), "Helper.Init should be Live");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "Init"), "Helper.Init should not be Dead");
    }

    [TestMethod]
    public void Analyze_StaticFieldDirectAccess_InitializesClassAndMarksTargetsLive() {
        string prodSource = @"
namespace PlayMore35;

public class Target {
    public static readonly int Value = Calculate();
    private static int Calculate() => 42;
}

public class Program {
    public static void Main() {
        var v = Target.Value;
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "Calculate"), "Target.Calculate should be Live");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "Calculate"), "Target.Calculate should not be Dead");
    }

    [TestMethod]
    public void Analyze_PolyfillAttributesInNullableAttributesFile_ExcludedFromDeadReporting() {
        string polyfillSource = @"
namespace System.Diagnostics.CodeAnalysis;

public sealed class MaybeNullWhenAttribute : System.Attribute {
    public MaybeNullWhenAttribute(bool returnValue) => ReturnValue = returnValue;
    public bool ReturnValue { get; }
}

public sealed class NotNullWhenAttribute : System.Attribute {
    public NotNullWhenAttribute(bool returnValue) => ReturnValue = returnValue;
    public bool ReturnValue { get; }
}
";
        string mainSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {}
}
";
        var tree1 = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
            polyfillSource,
            Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Latest),
            path: @"C:\Repo\PlayMore35\Properties\NullableAttributes.cs"
        );
        var tree2 = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
            mainSource,
            Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Latest),
            path: @"C:\Repo\PlayMore35\Program.cs"
        );

        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", new[] { tree1, tree2 });
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsFalse(result.DeadMethods.Any(m => m.FilePath.EndsWith("NullableAttributes.cs")), "NullableAttributes.cs methods must be excluded from DeadMethods");
    }

    [TestMethod]
    public void Analyze_DesignerBoilerplateInDesignerFiles_ExcludedFromDeadReporting() {
        string resourcesSource = @"
namespace PlayMore35.Properties;

public class Resources {
    internal Resources() {}
    public static string Culture { get; set; }
}
";
        string settingsSource = @"
namespace PlayMore35.Properties;

public class Settings {
    public static Settings Default => new Settings();
}
";
        string mainSource = @"
namespace PlayMore35;
public class Program {
    public static void Main() {}
}
";
        var tree1 = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
            resourcesSource,
            Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Latest),
            path: @"C:\Repo\PlayMore35\Properties\Resources.Designer.cs"
        );
        var tree2 = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
            settingsSource,
            Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Latest),
            path: @"C:\Repo\PlayMore35\Properties\Settings.Designer.cs"
        );
        var tree3 = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
            mainSource,
            Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Latest),
            path: @"C:\Repo\PlayMore35\Program.cs"
        );

        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", new[] { tree1, tree2, tree3 });
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsFalse(result.DeadMethods.Any(m => m.FilePath.EndsWith("Resources.Designer.cs")), "Resources.Designer.cs methods must be excluded from DeadMethods");
        Assert.IsFalse(result.DeadMethods.Any(m => m.FilePath.EndsWith("Settings.Designer.cs")), "Settings.Designer.cs methods must be excluded from DeadMethods");
    }

    [TestMethod]
    public void Analyze_DeadClassWithFieldInitializer_TargetsRemainDead() {
        string prodSource = @"
namespace PlayMore35;

public class DeadClass {
    public static readonly int Unused = DeadHelper();
    private static int DeadHelper() => 123;
}

public class Program {
    public static void Main() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadHelper"), "DeadHelper in unreferenced class must remain Dead");
    }

    [TestMethod]
    public void Analyze_DomainEngineInterfaces_MarkedAsProductionRootsWithoutAuthorizedDomainApi() {
        string prodSource = @"
namespace PlayMore35;

public interface ICharacterSession {
    void SessionMethod();
    string Status { get; }
}

public interface IRulesCatalog {
    void CatalogMethod();
}

public interface ISubsystemEngine {
    void EngineMethod();
}

public class Program {
    public static void Main() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "SessionMethod"), "ICharacterSession.SessionMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "get_Status"), "ICharacterSession.Status should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "CatalogMethod"), "IRulesCatalog.CatalogMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "EngineMethod"), "ISubsystemEngine.EngineMethod should be Live");

        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "SessionMethod"), "SessionMethod must not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "get_Status"), "get_Status must not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "CatalogMethod"), "CatalogMethod must not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "EngineMethod"), "EngineMethod must not be Dead");
    }

    [TestMethod]
    public void Analyze_DomainEngineImplementations_MarkPublicMembersLive_AndUncalledPrivateHelpersDead() {
        string prodSource = @"
namespace PlayMore35;

public interface ICharacterSession {
    void SessionMethod();
}

public class CharacterSession : ICharacterSession {
    public void SessionMethod() {
        CalledSessionHelper();
    }
    public void ExtraPublicMethod() {}
    private void CalledSessionHelper() {}
    private void DeadSessionHelper() {}
}

public interface IRulesCatalog {
    void CatalogMethod();
}

public class GameRulesCatalog : IRulesCatalog {
    public void CatalogMethod() {}
    private void DeadCatalogHelper() {}
}

public class SubsystemEngine {
    public void EngineMethod() {
        CalledEngineHelper();
    }
    private void CalledEngineHelper() {}
    private void DeadEngineHelper() {}
}

public class Program {
    public static void Main() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "SessionMethod"), "SessionMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "ExtraPublicMethod"), "ExtraPublicMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "CalledSessionHelper"), "CalledSessionHelper should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "CatalogMethod"), "CatalogMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "EngineMethod"), "EngineMethod should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "CalledEngineHelper"), "CalledEngineHelper should be Live");

        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadSessionHelper"), "DeadSessionHelper should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadCatalogHelper"), "DeadCatalogHelper should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadEngineHelper"), "DeadEngineHelper should be Dead");

        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "CalledSessionHelper"), "CalledSessionHelper must not be Dead");
        Assert.IsFalse(result.DeadMethods.Any(m => m.Name == "CalledEngineHelper"), "CalledEngineHelper must not be Dead");
    }

    [TestMethod]
    public void Analyze_CustomClassImplementingDomainEngineInterface_MarksInterfaceMembersLive_AndNonInterfaceMembersDeadWhenUncalled() {
        string prodSource = @"
namespace PlayMore35;

public interface ICharacterSession {
    void InterfaceWork();
}

public class CustomSession : ICharacterSession {
    public void InterfaceWork() {}
    public void NonInterfacePublicWork() {}
    private void PrivateUncalledWork() {}
}

public class ExplicitSession : ICharacterSession {
    void ICharacterSession.InterfaceWork() {}
    private void ExplicitPrivateUncalledWork() {}
}

public class Program {
    public static void Main() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "InterfaceWork" && m.ContainingType.EndsWith("CustomSession")), "CustomSession.InterfaceWork should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.ContainingType.EndsWith("ExplicitSession") && m.Name.EndsWith("InterfaceWork")), "ExplicitSession.InterfaceWork should be Live");

        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "NonInterfacePublicWork"), "NonInterfacePublicWork on custom class should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "PrivateUncalledWork"), "PrivateUncalledWork should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "ExplicitPrivateUncalledWork"), "ExplicitPrivateUncalledWork should be Dead");
    }

    [TestMethod]
    public void Analyze_DomainEngineAndViewModelRoots_RecognizedWithoutAuthorizedDomainApi() {
        string prodSource = @"
namespace PlayMore35;

public class Timeline {
    public void Advance() {}
    private void DeadTimelineHelper() {}
}

public class Effect {
    public Effect AddSlot() => this;
    private void DeadEffectHelper() {}
}

public class TestViewModel {
    public void SelectRow() {}
    private void DeadViewModelHelper() {}
}

public class Program {
    public static void Main() {}
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "Advance"), "Timeline.Advance should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "AddSlot"), "Effect.AddSlot should be Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "SelectRow"), "TestViewModel.SelectRow should be Live");

        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadTimelineHelper"), "DeadTimelineHelper should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadEffectHelper"), "DeadEffectHelper should be Dead");
        Assert.IsTrue(result.DeadMethods.Any(m => m.Name == "DeadViewModelHelper"), "DeadViewModelHelper should be Dead");
    }

    [TestMethod]
    public void Analyze_WinFormsDataGridViewElementOverridesAndMessageFilter_AndExplicitDomainInterfaceImpl_AreLive() {
        string prodSource = @"
namespace System.Windows.Forms {
    public class DataGridViewElement {
        protected virtual void Paint() {}
    }
    public class DataGridViewCell : DataGridViewElement {
        protected override void Paint() {}
    }
    public interface IMessageFilter {
        bool PreFilterMessage();
    }
}

namespace PlayMore35 {
    public interface ICharacterSession {
        void GetSessionAtLevel();
    }

    public class CharacterSession : ICharacterSession {
        void ICharacterSession.GetSessionAtLevel() {}
    }

    public class CustomCell : System.Windows.Forms.DataGridViewCell {
        protected override void Paint() => PaintHelper();
        private void PaintHelper() {}
    }

    public class OverlayControl : System.Windows.Forms.IMessageFilter {
        bool System.Windows.Forms.IMessageFilter.PreFilterMessage() => FilterHelper();
        private bool FilterHelper() => true;
    }

    public class Program {
        public static void Main() {}
    }
}
";
        var prodCompilation = TestCompilationHelper.CreateCompilation("PlayMore35", prodSource);
        var testCompilation = TestCompilationHelper.CreateCompilation("PlayMore35.Tests", "// empty");

        var analyzer = new ReachabilityAnalyzer();
        var result = analyzer.Analyze(prodCompilation, testCompilation);

        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "PaintHelper"), "DataGridViewCell.Paint override should make PaintHelper Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.Name == "FilterHelper"), "IMessageFilter.PreFilterMessage should make FilterHelper Live");
        Assert.IsTrue(result.LiveMethods.Any(m => m.ContainingType.EndsWith("CharacterSession") && m.Name.EndsWith("GetSessionAtLevel")), "Explicit ICharacterSession impl on CharacterSession should be Live");
    }
}
