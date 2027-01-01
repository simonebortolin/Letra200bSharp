import { dotnet } from './_framework/dotnet.js'
import * as webBluetooth from './webBluetooth.js'

const runtime = await dotnet.withDiagnosticTracing(false).create();
runtime.setModuleImports('webBluetooth', webBluetooth);
await runtime.runMain(runtime.getConfig().mainAssemblyName, []);
