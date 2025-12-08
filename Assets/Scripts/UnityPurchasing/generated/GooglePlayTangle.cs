// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("nFXWVV/XWgoNnHMOpcOOqYEfB59OwGuWhclfyEL8XxOBbRRUAGmbBSgZs1M0k5suWqT12e80Loofh1/1Pt+4PYUYYXH9+2gv0SR21tVNMzrHSYzxStIkjyRR4/BD6OLGWlzGHackKiUVpyQvJ6ckJCWNf7lmksNXbDsU/6kbXIshXpfdftPLvnrm4fEVpyQHFSgjLA+jbaPSKCQkJCAlJmrekFUIPJufHfAG1jzl+L7Ipx1eUnMSvVm23YbevAR2DxwUvKxsuth2pwuyQxkul8eZA5hCUAhzwLxmrX9wdJ5rPv1CwHGQMcBCZrb9rplNPYN6wevpyOhRLahGI4Db9VxeXTQCXcGknhUkooQp19dJqMNb9cg0aLQhBDJMbwhEbCcmJCUk");
        private static int[] order = new int[] { 7,3,11,4,9,9,10,7,13,13,10,11,12,13,14 };
        private static int key = 37;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
