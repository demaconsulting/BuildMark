// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

namespace DemaConsulting.BuildMark.Tests;

/// <summary>
///     Non-parallel test collection for the test classes that change process-wide state.
/// </summary>
/// <remarks>
///     Test classes that replace <see cref="Console.Out"/> or <see cref="Console.Error"/>, set
///     <see cref="Environment.ExitCode"/>, or change the current directory or environment variables race
///     each other when run in parallel, so every such class joins this one collection. Assembly-wide
///     parallelization is also disabled (see <c>AssemblyInfo.cs</c>); the collection keeps these classes
///     serialized even if that is enabled later.
/// </remarks>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCollection
{
    /// <summary>
    ///     Name of the collection, used by <c>[Collection(ConsoleCollection.Name)]</c>.
    /// </summary>
    public const string Name = "Console";

    /// <summary>
    ///     Prevents instantiation; the class only names and defines the collection.
    /// </summary>
    private ConsoleCollection()
    {
    }
}
