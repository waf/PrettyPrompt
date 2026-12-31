#region License Header
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
#endregion

using System.Threading.Tasks;
using NSubstitute;
using Xunit;
using static System.ConsoleKey;
using static System.ConsoleModifiers;
using static PrettyPrompt.Tests.ConsoleStub;

namespace PrettyPrompt.Tests;

public class ResizingAndScrollingTests
{
    /// <summary>
    /// Triggered crash: https://github.com/waf/PrettyPrompt/issues/23
    /// </summary>
    [Fact]
    public async Task ScrollDown_PressUp()
    {
        var console = NewConsole();

        console.StubInput(
            Input($" ", () => console.WindowTop.Returns(10)), //scroll down by 10
            Input($"{UpArrow}{Enter}"));

        var prompt = new Prompt(console: console);
        var result = await prompt.ReadLineAsync();
    }

    /// <summary>
    /// Triggered crash mentioned in https://github.com/waf/PrettyPrompt/issues/23.
    /// </summary>
    [Fact]
    public async Task WriteNewLines_ScrollUp_WriteLetter()
    {
        var console = NewConsole(height: 3);

        console.StubInput(
            Input($"{Shift}{Enter}"),
            Input($"{Shift}{Enter}"),
            Input($"{Shift}{Enter}"),
            Input($"{Shift}{Enter}", () => console.WindowTop.Returns(1)), //new line scrolls down 1 row
            Input($"{Shift}{Enter}", () => console.WindowTop.Returns(2)), //new line scrolls down 1 row
            Input($"{Shift}{Enter}", () => console.WindowTop.Returns(3)), //new line scrolls down 1 row
            Input($"{Shift}{Enter}", () => console.WindowTop.Returns(4)), //new line scrolls down 1 row
            Input($" ", () => console.WindowTop.Returns(0)), //scroll up to start
            Input($"{A}{Enter}"));

        var prompt = new Prompt(console: console);
        var result = await prompt.ReadLineAsync();
    }

    /// <summary>
    /// Triggered crash: https://github.com/waf/PrettyPrompt/issues/29
    /// </summary>
    [Fact]
    public async Task WindowNarrowerThanPromt()
    {
        var console = NewConsole(width: 5);
        console.StubInput(Input($"{Enter}"));
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: "LOOOONG_PROMPT--->>"));
        await prompt.ReadLineAsync();
    }

    /// <summary>
    /// Triggered crash mentioned in https://github.com/waf/PrettyPrompt/issues/29.
    /// </summary>
    [Fact]
    public async Task WindowNarrowerThanPromt_WriteLetter()
    {
        var console = NewConsole(width: 50);
        console.StubInput(
            Input($"a", () => console.BufferWidth.Returns(5)),
            Input($"a{Enter}"));

        var prompt = CompletionTests.ConfigurePrompt(console, new PromptConfiguration(prompt: "LOOOONG_PROMPT--->>"));
        await prompt.ReadLineAsync();
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("a long prompt> ")]
    [InlineData("中文> ")]
    [InlineData("\u001b[0m\u001b[0m\u001b[0m> ")]
    public async Task FullWidthPrompt_KeepsTypedInputVisible(string promptText)
    {
        var console = NewConsole(width: 5);
        console.StubInput($"x{Enter}");
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: promptText));

        var result = await prompt.ReadLineAsync();

        Assert.Equal("x", result.Text);
        Assert.Contains(promptText, console.GetAllOutput());
        console.Received().WriteLine("");
        Assert.Contains("x", console.GetAllOutput());
    }

    [Fact]
    public async Task OneCellAfterPrompt_AllowsWideInputAndFollowingCharacters()
    {
        var console = NewConsole(width: 7);
        console.StubInput($"x好yz{Enter}");
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: "中文> "));

        var result = await prompt.ReadLineAsync();

        Assert.Equal("x好yz", result.Text);
        Assert.Contains("好", console.GetAllOutput());
        Assert.Contains("z", console.GetAllOutput());
    }

    [Fact]
    public async Task ShrinkingWindow_RedrawsInputBelowPrompt()
    {
        var console = NewConsole(width: 12);
        console.StubInput(
            Input($"a"),
            Input($"b", () => console.BufferWidth.Returns(6)),
            Input($"c{Enter}"));
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: "中文> "));

        var result = await prompt.ReadLineAsync();

        Assert.Equal("abc", result.Text);
        Assert.Contains("ab", console.GetAllOutput());
        Assert.Contains("c", console.GetAllOutput());
    }

    [Fact]
    public async Task ShrinkingWindowOnSubmit_RewrapsExistingInput()
    {
        var console = NewConsole(width: 8);
        console.StubInput(
            Input($"abc"),
            Input($"{Enter}", () => console.BufferWidth.Returns(6)));
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: "中文> "));

        var result = await prompt.ReadLineAsync();

        Assert.Equal("abc", result.Text);
        Assert.Contains("abc", console.GetFinalOutput());
    }

    [Fact]
    public async Task PromptThatFitsInDisplayCells_StaysInline()
    {
        const string promptText = "a\u0301b\u0301> ";
        var console = NewConsole(width: 6);
        console.StubInput($"x{Enter}");
        var prompt = new Prompt(console: console, configuration: new PromptConfiguration(prompt: promptText));

        await prompt.ReadLineAsync();

        console.DidNotReceive().WriteLine("");
        Assert.Contains("x", console.GetAllOutput());
    }

    /// <summary>
    /// Triggered crash: https://github.com/waf/PrettyPrompt/issues/28
    /// </summary>
    [Fact]
    public async Task LongInput_NarrowWindowWidth_WriteLetter()
    {
        var console = NewConsole(width: 20);
        console.StubInput(
            Input($"aaaaaaaaaaaaaaa", () => console.BufferWidth.Returns(10)),
            Input($"{Enter}"));
        var prompt = new Prompt(console: console);
        await prompt.ReadLineAsync();
    }
}
