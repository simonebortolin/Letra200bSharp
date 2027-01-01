// The thinnest possible bridge to Web Bluetooth - see WebBluetoothDeviceProvider.cs for the rest.
const devices = new Map();

export async function isAvailable() {
    return !!navigator.bluetooth && await navigator.bluetooth.getAvailability();
}

export async function requestDevice(namePrefix, serviceUuid) {
    try {
        const device = await navigator.bluetooth.requestDevice({
            filters: [{ namePrefix }, { services: [serviceUuid] }],
            optionalServices: [serviceUuid]
        });
        if (!devices.has(device.id)) {
            devices.set(device.id, { device });
        }
        return device.id;
    } catch (error) {
        // What the browser throws when the user closes the picker.
        if (error.name === 'NotFoundError') {
            return null;
        }
        throw error;
    }
}

export function getName(id) {
    return devices.get(id).device.name ?? 'LetraTag 200B';
}

export async function connect(id, serviceUuid, requestUuid, replyUuid, onReply, onDisconnected) {
    const entry = devices.get(id);
    const server = await entry.device.gatt.connect();
    entry.onDisconnected = () => onDisconnected();
    entry.device.addEventListener('gattserverdisconnected', entry.onDisconnected);

    const service = await server.getPrimaryService(serviceUuid);
    entry.request = await service.getCharacteristic(requestUuid);
    entry.reply = await service.getCharacteristic(replyUuid);
    entry.onReply = event => {
        const view = event.target.value;
        const bytes = new Uint8Array(view.buffer, view.byteOffset, view.byteLength);
        onReply(Array.from(bytes, b => b.toString(16).padStart(2, '0')).join(''));
    };
    entry.reply.addEventListener('characteristicvaluechanged', entry.onReply);
    await entry.reply.startNotifications();
}

export async function write(id, packet) {
    await devices.get(id).request.writeValueWithoutResponse(packet);
}

export function disconnect(id) {
    const entry = devices.get(id);
    entry.reply?.removeEventListener('characteristicvaluechanged', entry.onReply);
    entry.device.removeEventListener('gattserverdisconnected', entry.onDisconnected);
    entry.device.gatt.disconnect();
    entry.request = entry.reply = undefined;
}
