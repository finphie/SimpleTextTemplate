using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using SimpleTextTemplate.Generator.Tests.Extensions;
using SimpleTextTemplate.Tests.TestData;
using static SimpleTextTemplate.Generator.Tests.Constants;
using static SimpleTextTemplate.Generator.Tests.GeneratorRunner;
using static SimpleTextTemplate.Generator.Tests.SourceCode;

namespace SimpleTextTemplate.Generator.Tests;

public sealed class TemplateRendererIgnoreCaseTest
{
    [Test]
    public async Task 既定では大文字と小文字を区別する()
    {
        var (_, diagnostics) = await RunAsync(Get<DoubleContextTestData>("{{ doublefield }}"));

        await Assert.That(diagnostics.Count).IsEqualTo(1);
        await Assert.That(diagnostics[0].Id).IsEqualTo("STT1002");
    }

    [Test]
    public async Task 大文字と小文字を無視しても一致しない識別子_STT1002()
    {
        var source = Get<DoubleContextTestData>("{{ doublefield }}{{ Unknown }}");
        var (_, diagnostics) = await RunAsync(source, new OptionsProvider());

        await Assert.That(diagnostics.Count).IsEqualTo(1);
        await Assert.That(diagnostics[0].Id).IsEqualTo("STT1002");
    }

    [Test]
    public async Task 大文字と小文字を無視して宣言時のメンバー名を使う()
    {
        var source = Get<DoubleContextTestData>("{{ doublefield:N3 }}{{ DOUBLESTATICPROPERTY }}");
        var (compilation, diagnostics) = await RunAsync(source, new OptionsProvider());

        await Assert.That(diagnostics).IsEmpty();

        var methods = compilation.GetInterceptInfo().Dequeue().Methods;
        var field = methods.Dequeue();
        await Assert.That(field.Text[0]).IsEqualTo(GetContextArgumentString<DoubleContextTestData>("DoubleField", false));
        await Assert.That(field.Format).IsEqualTo("\"N3\"");
        await Assert.That(methods.Dequeue().Text[0]).IsEqualTo(GetContextArgumentString<DoubleContextTestData>("DoubleStaticProperty", true));
    }

    [Test]
    public async Task 完全一致を優先し曖昧な識別子だけを報告する()
    {
        const string Source = """
            using System.Buffers;
            using SimpleTextTemplate;

            var writer = TemplateWriter.Create(new ArrayBufferWriter<byte>());
            var context = new Context();
            TemplateRenderer.Render(ref writer, "{{ Name }}{{ NAME }}{{ name }}", in context);

            class Context
            {
                public int Name => 1;
                public int NAME => 2;
            }
            """;
        var (_, diagnostics) = await RunAsync(Source, new OptionsProvider());

        await Assert.That(diagnostics.Count).IsEqualTo(1);
        await Assert.That(diagnostics[0].Id).IsEqualTo("STT1007");
    }

    sealed class OptionsProvider : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options();

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

        sealed class Options : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            {
                value = key == "build_property.SimpleTextTemplateIgnoreCase" ? "true" : null;
                return value is not null;
            }
        }
    }
}
